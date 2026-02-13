using System.Data;
using System.Data.Common;
using Microsoft.Data.SqlClient;
using DatabaseViewer.Services;

namespace DatabaseViewer.Services.Providers;

/// <summary>
/// SQL Server specific database provider
/// </summary>
public class SqlServerProvider : IDatabaseProvider
{
    public DbConnection CreateConnection(string connectionString)
    {
        return new SqlConnection(connectionString);
    }

    public DbCommand CreateCommand(string query, DbConnection connection)
    {
        return new SqlCommand(query, (SqlConnection)connection);
    }

    public string EscapeIdentifier(string identifier)
    {
        return $"[{identifier}]";
    }

    public string SanitizeIdentifier(string identifier)
    {
        return identifier.Replace("[", "").Replace("]", "").Replace("'", "").Replace(";", "");
    }

    public string GetTablesQuery()
    {
        return @"
            SELECT TABLE_NAME 
            FROM INFORMATION_SCHEMA.TABLES 
            WHERE TABLE_TYPE = 'BASE TABLE'
            ORDER BY TABLE_NAME";
    }

    public string GetTableColumnsQuery()
    {
        return @"
            SELECT COLUMN_NAME 
            FROM INFORMATION_SCHEMA.COLUMNS 
            WHERE TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";
    }

    public string GetTableColumnTypesQuery()
    {
        return @"
            SELECT COLUMN_NAME, DATA_TYPE 
            FROM INFORMATION_SCHEMA.COLUMNS 
            WHERE TABLE_NAME = @TableName
            ORDER BY ORDINAL_POSITION";
    }

    public string BuildPaginatedQuery(string tableName, string sortColumn, string sortDirection,
        int pageNumber, int pageSize, string? filterColumn, string? filterValue, out DbParameter? filterParameter)
    {
        var escapedTableName = EscapeIdentifier(tableName);
        var escapedSortColumn = EscapeIdentifier(sortColumn);
        var orderByDirection = sortDirection == "desc" ? "DESC" : "ASC";
        var startRow = (pageNumber - 1) * pageSize + 1;
        var endRow = pageNumber * pageSize;

        var whereClause = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? ""
            : $" WHERE {EscapeIdentifier(filterColumn)} LIKE @FilterValue";

        filterParameter = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? null
            : new SqlParameter("@FilterValue", $"%{filterValue}%");

        return $@"
            SELECT * 
            FROM (
                SELECT *, ROW_NUMBER() OVER (ORDER BY {escapedSortColumn} {orderByDirection}) AS RowNum
                FROM {escapedTableName}
                {whereClause}
            ) AS NumberedRows
            WHERE RowNum >= {startRow} AND RowNum <= {endRow}
            ORDER BY {escapedSortColumn} {orderByDirection}";
    }

    public string BuildCountQuery(string tableName, string? filterColumn, string? filterValue, out DbParameter? filterParameter)
    {
        var escapedTableName = EscapeIdentifier(tableName);
        var whereClause = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? ""
            : $" WHERE {EscapeIdentifier(filterColumn)} LIKE @FilterValue";

        filterParameter = string.IsNullOrEmpty(filterColumn) || string.IsNullOrEmpty(filterValue)
            ? null
            : new SqlParameter("@FilterValue", $"%{filterValue}%");

        return $"SELECT COUNT(*) FROM {escapedTableName}{whereClause}";
    }

    public DbDataAdapter CreateDataAdapter(DbCommand command)
    {
        return new SqlDataAdapter((SqlCommand)command);
    }

    public void AddParameter(DbCommand command, string parameterName, object value)
    {
        ((SqlCommand)command).Parameters.AddWithValue(parameterName, value);
    }

    public string GetLikeOperator()
    {
        return "LIKE";
    }

    public bool IsImageDataType(string dataType)
    {
        var lowerDataType = dataType.ToLower();
        return lowerDataType == "image" ||
               lowerDataType == "varbinary" ||
               lowerDataType == "binary" ||
               lowerDataType.Contains("binary");
    }

    public string GetTableSchemaQuery()
    {
        return @"
            SELECT 
                c.COLUMN_NAME,
                c.DATA_TYPE,
                CASE 
                    WHEN c.CHARACTER_MAXIMUM_LENGTH IS NOT NULL THEN c.CHARACTER_MAXIMUM_LENGTH
                    WHEN c.NUMERIC_PRECISION IS NOT NULL THEN c.NUMERIC_PRECISION
                    ELSE NULL
                END AS MAX_LENGTH,
                c.IS_NULLABLE,
                c.COLUMN_DEFAULT,
                CASE WHEN col.is_identity = 1 THEN 1 ELSE 0 END AS IS_IDENTITY,
                c.NUMERIC_PRECISION,
                c.NUMERIC_SCALE,
                c.ORDINAL_POSITION
            FROM INFORMATION_SCHEMA.COLUMNS c
            INNER JOIN sys.tables t ON t.name = c.TABLE_NAME
            INNER JOIN sys.columns col ON col.object_id = t.object_id AND col.name = c.COLUMN_NAME
            WHERE c.TABLE_NAME = @TableName
            ORDER BY c.ORDINAL_POSITION";
    }

    public string GetTableIndexesQuery()
    {
        return @"
            SELECT 
                i.name AS IndexName,
                c.name AS ColumnName,
                CASE 
                    WHEN i.type = 1 THEN 'CLUSTERED'
                    WHEN i.type = 2 THEN 'NONCLUSTERED'
                    ELSE 'OTHER'
                END AS IndexType,
                i.is_unique AS IsUnique
            FROM sys.indexes i
            INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
            INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
            INNER JOIN sys.tables t ON i.object_id = t.object_id
            WHERE t.name = @TableName
                AND i.type > 0
            ORDER BY i.name, ic.key_ordinal";
    }

    public string GetTableConstraintsQuery()
    {
        return @"
            SELECT 
                kc.CONSTRAINT_NAME,
                tc.CONSTRAINT_TYPE,
                kc.COLUMN_NAME,
                NULL AS ReferencedTable,
                NULL AS ReferencedColumn,
                NULL AS CheckExpression
            FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS tc
            INNER JOIN INFORMATION_SCHEMA.KEY_COLUMN_USAGE kc 
                ON tc.CONSTRAINT_NAME = kc.CONSTRAINT_NAME
            WHERE tc.TABLE_NAME = @TableName
                AND tc.CONSTRAINT_TYPE IN ('PRIMARY KEY', 'UNIQUE')
            
            UNION ALL
            
            SELECT 
                fk.name AS CONSTRAINT_NAME,
                'FOREIGN KEY' AS CONSTRAINT_TYPE,
                c1.name AS COLUMN_NAME,
                OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
                c2.name AS ReferencedColumn,
                NULL AS CheckExpression
            FROM sys.foreign_keys fk
            INNER JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id
            INNER JOIN sys.columns c1 ON fkc.parent_object_id = c1.object_id AND fkc.parent_column_id = c1.column_id
            INNER JOIN sys.columns c2 ON fkc.referenced_object_id = c2.object_id AND fkc.referenced_column_id = c2.column_id
            INNER JOIN sys.tables t ON fk.parent_object_id = t.object_id
            WHERE t.name = @TableName
            
            UNION ALL
            
            SELECT 
                cc.name AS CONSTRAINT_NAME,
                'CHECK' AS CONSTRAINT_TYPE,
                NULL AS COLUMN_NAME,
                NULL AS ReferencedTable,
                NULL AS ReferencedColumn,
                cc.definition AS CheckExpression
            FROM sys.check_constraints cc
            INNER JOIN sys.tables t ON cc.parent_object_id = t.object_id
            WHERE t.name = @TableName
            
            UNION ALL
            
            SELECT 
                dc.name AS CONSTRAINT_NAME,
                'DEFAULT' AS CONSTRAINT_TYPE,
                c.name AS COLUMN_NAME,
                NULL AS ReferencedTable,
                NULL AS ReferencedColumn,
                dc.definition AS CheckExpression
            FROM sys.default_constraints dc
            INNER JOIN sys.columns c ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
            INNER JOIN sys.tables t ON dc.parent_object_id = t.object_id
            WHERE t.name = @TableName
            ORDER BY CONSTRAINT_TYPE, CONSTRAINT_NAME";
    }

    public string GetTablePropertiesQuery()
    {
        return @"
            SELECT 
                ISNULL((SELECT SUM(ps.row_count) 
                        FROM sys.dm_db_partition_stats ps 
                        WHERE ps.object_id = t.object_id AND ps.index_id IN (0, 1)), 0) AS [RowCount],
                CAST(ROUND((
                    SELECT ISNULL(SUM(CAST(au.total_pages AS BIGINT)), 0) * 8.0 / 1024.0
                    FROM sys.indexes i
                    INNER JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
                    INNER JOIN sys.allocation_units au ON p.partition_id = au.container_id
                    WHERE i.object_id = t.object_id
                ), 2) AS FLOAT) AS [SizeInMB],
                t.create_date AS [CreatedDate],
                t.modify_date AS [ModifiedDate]
            FROM sys.tables t
            WHERE t.name = @TableName";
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
                colDef += " IDENTITY(1,1)";
            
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
            var clusteredClause = index.IndexType == "CLUSTERED" ? "CLUSTERED " : "NONCLUSTERED ";
            sb.AppendLine($"CREATE {uniqueClause}{clusteredClause}INDEX {EscapeIdentifier(index.IndexName)}");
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
            case "VARCHAR":
            case "NVARCHAR":
            case "CHAR":
            case "NCHAR":
                var length = col.MaxLength > 0 ? col.MaxLength.ToString() : "MAX";
                if (length == "-1") length = "MAX";
                return $"{dataType}({length})";
            
            case "DECIMAL":
            case "NUMERIC":
                var precision = col.NumericPrecision ?? 18;
                var scale = col.NumericScale ?? 0;
                return $"{dataType}({precision},{scale})";
            
            case "FLOAT":
            case "REAL":
                if (col.NumericPrecision.HasValue)
                    return $"{dataType}({col.NumericPrecision})";
                return dataType;
            
            default:
                return dataType;
        }
    }
}

