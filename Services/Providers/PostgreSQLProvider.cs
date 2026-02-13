using System.Data;
using System.Data.Common;
using Npgsql;
using DatabaseViewer.Services;

namespace DatabaseViewer.Services.Providers;

/// <summary>
/// PostgreSQL specific database provider
/// </summary>
public class PostgreSQLProvider : IDatabaseProvider
{
    public DbConnection CreateConnection(string connectionString)
    {
        return new NpgsqlConnection(connectionString);
    }

    public DbCommand CreateCommand(string query, DbConnection connection)
    {
        return new NpgsqlCommand(query, (NpgsqlConnection)connection);
    }

    public string EscapeIdentifier(string identifier)
    {
        return $"\"{identifier}\"";
    }

    public string SanitizeIdentifier(string identifier)
    {
        return identifier.Replace("\"", "").Replace("'", "").Replace(";", "");
    }

    public string GetTablesQuery()
    {
        return @"
            SELECT table_name 
            FROM information_schema.tables 
            WHERE table_schema = 'public' 
            AND table_type = 'BASE TABLE'
            ORDER BY table_name";
    }

    public string GetTableColumnsQuery()
    {
        return @"
            SELECT column_name 
            FROM information_schema.columns 
            WHERE table_name = @TableName
            ORDER BY ordinal_position";
    }

    public string GetTableColumnTypesQuery()
    {
        return @"
            SELECT column_name, data_type 
            FROM information_schema.columns 
            WHERE table_name = @TableName
            ORDER BY ordinal_position";
    }

    public string BuildPaginatedQuery(string tableName, string sortColumn, string sortDirection,
        int pageNumber, int pageSize, string? filterColumn, string? filterValue, out DbParameter? filterParameter)
    {
        var escapedTableName = EscapeIdentifier(tableName);
        var escapedSortColumn = EscapeIdentifier(sortColumn);
        var orderByDirection = sortDirection == "desc" ? "DESC" : "ASC";
        var offset = (pageNumber - 1) * pageSize;

        var whereClause = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? ""
            : $" WHERE {EscapeIdentifier(filterColumn)} ILIKE @FilterValue";

        filterParameter = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? null
            : new NpgsqlParameter("@FilterValue", $"%{filterValue}%");

        return $@"
            SELECT * 
            FROM {escapedTableName}
            {whereClause}
            ORDER BY {escapedSortColumn} {orderByDirection}
            LIMIT {pageSize} OFFSET {offset}";
    }

    public string BuildCountQuery(string tableName, string? filterColumn, string? filterValue, out DbParameter? filterParameter)
    {
        var escapedTableName = EscapeIdentifier(tableName);
        var whereClause = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? ""
            : $" WHERE {EscapeIdentifier(filterColumn)} ILIKE @FilterValue";

        filterParameter = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? null
            : new NpgsqlParameter("@FilterValue", $"%{filterValue}%");

        return $"SELECT COUNT(*) FROM {escapedTableName}{whereClause}";
    }

    public DbDataAdapter CreateDataAdapter(DbCommand command)
    {
        return new NpgsqlDataAdapter((NpgsqlCommand)command);
    }

    public void AddParameter(DbCommand command, string parameterName, object value)
    {
        ((NpgsqlCommand)command).Parameters.AddWithValue(parameterName, value);
    }

    public string GetLikeOperator()
    {
        return "ILIKE";
    }

    public bool IsImageDataType(string dataType)
    {
        var lowerDataType = dataType.ToLower();
        return lowerDataType == "bytea" ||
               lowerDataType.Contains("binary");
    }

    public string GetTableSchemaQuery()
    {
        return @"
            SELECT 
                c.column_name,
                c.data_type,
                CASE 
                    WHEN c.character_maximum_length IS NOT NULL THEN c.character_maximum_length
                    WHEN c.numeric_precision IS NOT NULL THEN c.numeric_precision
                    ELSE NULL
                END AS max_length,
                c.is_nullable,
                c.column_default,
                CASE WHEN c.is_identity = 'YES' THEN 1 ELSE 0 END AS is_identity,
                c.numeric_precision,
                c.numeric_scale,
                c.ordinal_position
            FROM information_schema.columns c
            WHERE c.table_name = @TableName
                AND c.table_schema = 'public'
            ORDER BY c.ordinal_position";
    }

    public string GetTableIndexesQuery()
    {
        return @"
            SELECT 
                i.indexname AS IndexName,
                a.attname AS ColumnName,
                CASE 
                    WHEN i.indexdef LIKE '%UNIQUE%' THEN 'UNIQUE'
                    ELSE 'NONCLUSTERED'
                END AS IndexType,
                CASE WHEN i.indexdef LIKE '%UNIQUE%' THEN true ELSE false END AS IsUnique
            FROM pg_indexes i
            INNER JOIN pg_class t ON t.relname = i.tablename
            INNER JOIN pg_index idx ON idx.indexrelid = (SELECT oid FROM pg_class WHERE relname = i.indexname)
            INNER JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY(idx.indkey)
            WHERE i.tablename = @TableName
                AND i.schemaname = 'public'
                AND t.relkind = 'r'
            ORDER BY i.indexname, array_position(idx.indkey, a.attnum)";
    }

    public string GetTableConstraintsQuery()
    {
        return @"
            SELECT 
                tc.constraint_name,
                tc.constraint_type,
                kcu.column_name,
                ccu.table_name AS ReferencedTable,
                ccu.column_name AS ReferencedColumn,
                cc.check_clause AS CheckExpression
            FROM information_schema.table_constraints tc
            LEFT JOIN information_schema.key_column_usage kcu 
                ON tc.constraint_name = kcu.constraint_name
            LEFT JOIN information_schema.constraint_column_usage ccu 
                ON tc.constraint_name = ccu.constraint_name
            LEFT JOIN information_schema.check_constraints cc 
                ON tc.constraint_name = cc.constraint_name
            WHERE tc.table_name = @TableName
                AND tc.table_schema = 'public'
            
            UNION ALL
            
            SELECT 
                conname AS constraint_name,
                'DEFAULT' AS constraint_type,
                a.attname AS column_name,
                NULL AS ReferencedTable,
                NULL AS ReferencedColumn,
                pg_get_expr(adbin, adrelid) AS CheckExpression
            FROM pg_constraint con
            INNER JOIN pg_class t ON con.conrelid = t.oid
            INNER JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = ANY(con.conkey)
            INNER JOIN pg_attrdef ad ON ad.adrelid = t.oid AND ad.adnum = a.attnum
            WHERE t.relname = @TableName
                AND con.contype = 'd'
            ORDER BY constraint_type, constraint_name";
    }

    public string GetTablePropertiesQuery()
    {
        return @"
            SELECT 
                COALESCE(ps.n_live_tup, 0) AS RowCount,
                COALESCE(pg_total_relation_size(c.oid) / 1024.0 / 1024.0, 0) AS SizeInMB,
                NULL AS CreatedDate,
                NULL AS ModifiedDate
            FROM pg_class c
            LEFT JOIN pg_stat_user_tables ps ON c.relname = ps.relname
            WHERE c.relname = @TableName
                AND c.relkind = 'r'";
    }

    public string GenerateTableDDL(string tableName, List<ColumnSchema> schema, List<IndexInfo> indexes, List<ConstraintInfo> constraints, DatabaseType databaseType)
    {
        var sb = new System.Text.StringBuilder();
        var escapedTableName = EscapeIdentifier(tableName);
        
        sb.AppendLine($"CREATE TABLE {escapedTableName} (");
        
        var columnDefs = new List<string>();
        foreach (var col in schema.OrderBy(c => c.OrdinalPosition ?? 0))
        {
            var colDef = $"    {EscapeIdentifier(col.ColumnName)} {GetDataTypeDefinition(col)}";
            
            if (col.IsIdentity)
                colDef += " GENERATED ALWAYS AS IDENTITY";
            
            if (!col.IsNullable)
                colDef += " NOT NULL";
            
            if (!string.IsNullOrEmpty(col.DefaultValue))
            {
                var defaultValue = col.DefaultValue.Trim();
                if (!defaultValue.StartsWith("(") && !defaultValue.StartsWith("'"))
                    defaultValue = $"({defaultValue})";
                colDef += $" DEFAULT {defaultValue}";
            }
            
            columnDefs.Add(colDef);
        }
        
        // Add primary key constraint if exists
        var pkConstraint = constraints.FirstOrDefault(c => c.ConstraintType == "PRIMARY KEY");
        if (pkConstraint != null && pkConstraint.Columns.Any())
        {
            var pkCols = string.Join(", ", pkConstraint.Columns.Select(c => EscapeIdentifier(c)));
            columnDefs.Add($"    CONSTRAINT {EscapeIdentifier(pkConstraint.ConstraintName)} PRIMARY KEY ({pkCols})");
        }
        
        sb.AppendLine(string.Join(",\n", columnDefs));
        sb.AppendLine(");");
        sb.AppendLine();
        
        // Add other constraints
        foreach (var constraint in constraints.Where(c => c.ConstraintType != "PRIMARY KEY"))
        {
            switch (constraint.ConstraintType)
            {
                case "FOREIGN KEY":
                    if (!string.IsNullOrEmpty(constraint.ReferencedTable))
                    {
                        var fkCols = string.Join(", ", constraint.Columns.Select(c => EscapeIdentifier(c)));
                        var refCols = !string.IsNullOrEmpty(constraint.ReferencedColumn) 
                            ? EscapeIdentifier(constraint.ReferencedColumn) 
                            : string.Join(", ", constraint.Columns.Select(c => EscapeIdentifier(c)));
                        sb.AppendLine($"ALTER TABLE {escapedTableName}");
                        sb.AppendLine($"    ADD CONSTRAINT {EscapeIdentifier(constraint.ConstraintName)}");
                        sb.AppendLine($"    FOREIGN KEY ({fkCols}) REFERENCES {EscapeIdentifier(constraint.ReferencedTable)} ({refCols});");
                        sb.AppendLine();
                    }
                    break;
                case "UNIQUE":
                    var uniqueCols = string.Join(", ", constraint.Columns.Select(c => EscapeIdentifier(c)));
                    sb.AppendLine($"ALTER TABLE {escapedTableName}");
                    sb.AppendLine($"    ADD CONSTRAINT {EscapeIdentifier(constraint.ConstraintName)} UNIQUE ({uniqueCols});");
                    sb.AppendLine();
                    break;
                case "CHECK":
                    if (!string.IsNullOrEmpty(constraint.CheckExpression))
                    {
                        sb.AppendLine($"ALTER TABLE {escapedTableName}");
                        sb.AppendLine($"    ADD CONSTRAINT {EscapeIdentifier(constraint.ConstraintName)} CHECK {constraint.CheckExpression};");
                        sb.AppendLine();
                    }
                    break;
            }
        }
        
        // Add indexes (non-primary, non-unique)
        foreach (var index in indexes.Where(i => !i.IsUnique && !constraints.Any(c => c.ConstraintType == "PRIMARY KEY" && c.ConstraintName == i.IndexName)))
        {
            var indexCols = string.Join(", ", index.Columns.Select(c => EscapeIdentifier(c)));
            var uniqueClause = index.IsUnique ? "UNIQUE " : "";
            sb.AppendLine($"CREATE {uniqueClause}INDEX {EscapeIdentifier(index.IndexName)}");
            sb.AppendLine($"    ON {escapedTableName} ({indexCols});");
            sb.AppendLine();
        }
        
        return sb.ToString();
    }

    private string GetDataTypeDefinition(ColumnSchema col)
    {
        var dataType = col.DataType.ToUpper();
        
        switch (dataType)
        {
            case "CHARACTER VARYING":
            case "VARCHAR":
                var length = col.MaxLength > 0 ? col.MaxLength.ToString() : "";
                return length == "" ? "VARCHAR" : $"VARCHAR({length})";
            
            case "CHARACTER":
            case "CHAR":
                var charLength = col.MaxLength > 0 ? col.MaxLength.ToString() : "1";
                return $"CHAR({charLength})";
            
            case "NUMERIC":
            case "DECIMAL":
                var precision = col.NumericPrecision ?? 18;
                var scale = col.NumericScale ?? 0;
                return $"{dataType}({precision},{scale})";
            
            case "DOUBLE PRECISION":
                return "DOUBLE PRECISION";
            
            case "REAL":
                return "REAL";
            
            default:
                return dataType;
        }
    }
}

