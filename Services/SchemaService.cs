using System.Data;
using System.Data.Common;
using System.Text;

namespace DatabaseViewer.Services;

public class SchemaService
{
    private readonly DatabaseService _databaseService;

    public SchemaService(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    /// <summary>
    /// Gets detailed column schema for a table
    /// </summary>
    public async Task<List<ColumnSchema>> GetTableSchemaAsync(string tableName)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Database not connected");

        var columns = new List<ColumnSchema>();

        var connectionString = _databaseService.GetConnectionString();
        if (connectionString == null)
            throw new InvalidOperationException("Connection string not available");

        using var connection = _databaseService.Provider.CreateConnection(connectionString);
        await connection.OpenAsync();

        var safeTableName = _databaseService.Provider.SanitizeIdentifier(tableName);
        var query = _databaseService.Provider.GetTableSchemaQuery();

        using var command = _databaseService.Provider.CreateCommand(query, connection);
        _databaseService.Provider.AddParameter(command, "@TableName", safeTableName);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var column = new ColumnSchema
            {
                ColumnName = reader.GetString(0),
                DataType = reader.GetString(1),
                MaxLength = reader.IsDBNull(2) ? null : Convert.ToInt32(reader.GetValue(2)),
                IsNullable = reader.GetString(3).ToUpper() == "YES",
                DefaultValue = reader.IsDBNull(4) ? null : reader.GetString(4),
                IsIdentity = !reader.IsDBNull(5) && ConvertToBoolean(reader.GetValue(5)),
                NumericPrecision = reader.IsDBNull(6) ? null : Convert.ToInt32(reader.GetValue(6)),
                NumericScale = reader.IsDBNull(7) ? null : Convert.ToInt32(reader.GetValue(7)),
                OrdinalPosition = reader.IsDBNull(8) ? null : Convert.ToInt32(reader.GetValue(8))
            };
            columns.Add(column);
        }

        return columns;
    }

    /// <summary>
    /// Gets all indexes for a table
    /// </summary>
    public async Task<List<IndexInfo>> GetTableIndexesAsync(string tableName)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Database not connected");

        var indexes = new Dictionary<string, IndexInfo>();

        var connectionString = _databaseService.GetConnectionString();
        if (connectionString == null)
            throw new InvalidOperationException("Connection string not available");

        using var connection = _databaseService.Provider.CreateConnection(connectionString);
        await connection.OpenAsync();

        var safeTableName = _databaseService.Provider.SanitizeIdentifier(tableName);
        var query = _databaseService.Provider.GetTableIndexesQuery();

        using var command = _databaseService.Provider.CreateCommand(query, connection);
        _databaseService.Provider.AddParameter(command, "@TableName", safeTableName);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var indexName = reader.GetString(0);
            var columnName = reader.GetString(1);
            var indexType = reader.GetString(2);
            var isUnique = !reader.IsDBNull(3) && ConvertToBoolean(reader.GetValue(3));

            if (!indexes.ContainsKey(indexName))
            {
                indexes[indexName] = new IndexInfo
                {
                    IndexName = indexName,
                    IndexType = indexType,
                    IsUnique = isUnique,
                    Columns = new List<string>()
                };
            }

            indexes[indexName].Columns.Add(columnName);
        }

        return indexes.Values.ToList();
    }

    /// <summary>
    /// Gets all constraints for a table
    /// </summary>
    public async Task<List<ConstraintInfo>> GetTableConstraintsAsync(string tableName)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Database not connected");

        var constraints = new List<ConstraintInfo>();

        var connectionString = _databaseService.GetConnectionString();
        if (connectionString == null)
            throw new InvalidOperationException("Connection string not available");

        using var connection = _databaseService.Provider.CreateConnection(connectionString);
        await connection.OpenAsync();

        var safeTableName = _databaseService.Provider.SanitizeIdentifier(tableName);
        var query = _databaseService.Provider.GetTableConstraintsQuery();

        using var command = _databaseService.Provider.CreateCommand(query, connection);
        _databaseService.Provider.AddParameter(command, "@TableName", safeTableName);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var columnName = reader.IsDBNull(2) ? null : reader.GetString(2);
            var constraint = new ConstraintInfo
            {
                ConstraintName = reader.GetString(0),
                ConstraintType = reader.GetString(1),
                Columns = columnName != null ? new List<string> { columnName } : new List<string>(),
                ReferencedTable = reader.IsDBNull(3) ? null : reader.GetString(3),
                ReferencedColumn = reader.IsDBNull(4) ? null : reader.GetString(4),
                CheckExpression = reader.IsDBNull(5) ? null : reader.GetString(5)
            };
            constraints.Add(constraint);
        }

        // Group constraints with multiple columns
        var groupedConstraints = constraints
            .GroupBy(c => new { c.ConstraintName, c.ConstraintType })
            .Select(g =>
            {
                var first = g.First();
                if (g.Count() > 1)
                {
                    first.Columns = g.SelectMany(c => c.Columns).Where(col => !string.IsNullOrEmpty(col)).Distinct().ToList();
                }
                else if (first.Columns.Count == 0 && first.ConstraintType == "CHECK")
                {
                    // For CHECK constraints without columns, try to get columns from the check expression if possible
                    // This is a fallback - most CHECK constraints don't have associated columns in the metadata
                    first.Columns = new List<string>();
                }
                return first;
            })
            .ToList();

        return groupedConstraints;
    }

    /// <summary>
    /// Gets table properties (row count, size, etc.)
    /// </summary>
    public async Task<TableProperties> GetTablePropertiesAsync(string tableName)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Database not connected");

        var connectionString = _databaseService.GetConnectionString();
        if (connectionString == null)
            throw new InvalidOperationException("Connection string not available");

        using var connection = _databaseService.Provider.CreateConnection(connectionString);
        await connection.OpenAsync();

        var safeTableName = _databaseService.Provider.SanitizeIdentifier(tableName);
        var escapedTableName = _databaseService.Provider.EscapeIdentifier(tableName);
        
        // Extract just the table name (without schema) for system views
        // sys.tables.name only contains the table name, not schema.table
        var tableNameOnly = safeTableName;
        if (tableNameOnly.Contains('.'))
        {
            var parts = tableNameOnly.Split('.');
            tableNameOnly = parts[parts.Length - 1]; // Get the last part (table name)
        }
        
        // Get row count using COUNT(*) for accuracy (works for both SQL Server and PostgreSQL)
        long rowCount = 0;
        try
        {
            var countQuery = $"SELECT COUNT(*) FROM {escapedTableName}";
            using var countCommand = _databaseService.Provider.CreateCommand(countQuery, connection);
            var countResult = await countCommand.ExecuteScalarAsync();
            if (countResult != null && countResult != DBNull.Value)
            {
                rowCount = Convert.ToInt64(countResult);
            }
        }
        catch (Exception ex)
        {
            // If COUNT fails, we'll try to get from system views as fallback
            System.Diagnostics.Debug.WriteLine($"Error getting row count with COUNT(*): {ex.Message}");
            rowCount = -1; // Use -1 as marker to get from system views
        }

        // Get other properties from system views
        var query = _databaseService.Provider.GetTablePropertiesQuery();

        using var command = _databaseService.Provider.CreateCommand(query, connection);
        _databaseService.Provider.AddParameter(command, "@TableName", tableNameOnly);

        using var reader = await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            try
            {
                var sizeInMB = 0.0;
                DateTime? createdDate = null;
                DateTime? modifiedDate = null;

                // RowCount from system view (if COUNT(*) failed)
                if (rowCount == -1 && !reader.IsDBNull(0))
                {
                    var rowCountValue = reader.GetValue(0);
                    if (rowCountValue != null)
                        rowCount = Convert.ToInt64(rowCountValue);
                }

                // SizeInMB
                if (!reader.IsDBNull(1))
                {
                    var sizeValue = reader.GetValue(1);
                    if (sizeValue != null)
                        sizeInMB = Convert.ToDouble(sizeValue);
                }

                // CreatedDate
                if (!reader.IsDBNull(2))
                {
                    try
                    {
                        createdDate = reader.GetDateTime(2);
                    }
                    catch
                    {
                        // Ignore if can't read as DateTime
                    }
                }

                // ModifiedDate
                if (!reader.IsDBNull(3))
                {
                    try
                    {
                        modifiedDate = reader.GetDateTime(3);
                    }
                    catch
                    {
                        // Ignore if can't read as DateTime
                    }
                }

                return new TableProperties
                {
                    TableName = tableName,
                    RowCount = rowCount >= 0 ? rowCount : 0, // Use COUNT(*) result if available, otherwise use system view or 0
                    SizeInMB = sizeInMB,
                    CreatedDate = createdDate,
                    ModifiedDate = modifiedDate
                };
            }
            catch (Exception ex)
            {
                // Log error for debugging
                System.Diagnostics.Debug.WriteLine($"Error reading table properties: {ex.Message}");
                return new TableProperties { TableName = tableName };
            }
        }

        return new TableProperties { TableName = tableName };
    }

    /// <summary>
    /// Exports table schema as DDL script
    /// </summary>
    public async Task<string> ExportTableSchemaAsync(string tableName)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Database not connected");

        var schema = await GetTableSchemaAsync(tableName);
        var indexes = await GetTableIndexesAsync(tableName);
        var constraints = await GetTableConstraintsAsync(tableName);

        return _databaseService.Provider.GenerateTableDDL(tableName, schema, indexes, constraints, _databaseService.DatabaseType);
    }

    /// <summary>
    /// Converts a database value to boolean, handling both integer (0/1) and boolean types
    /// </summary>
    private bool ConvertToBoolean(object value)
    {
        if (value == null || value == DBNull.Value)
            return false;

        if (value is bool boolValue)
            return boolValue;

        if (value is int intValue)
            return intValue == 1;

        if (value is long longValue)
            return longValue == 1;

        if (value is string stringValue)
        {
            if (stringValue.Equals("YES", StringComparison.OrdinalIgnoreCase) ||
                stringValue.Equals("TRUE", StringComparison.OrdinalIgnoreCase) ||
                stringValue == "1")
                return true;
        }

        return false;
    }
}

public class ColumnSchema
{
    public string ColumnName { get; set; } = "";
    public string DataType { get; set; } = "";
    public int? MaxLength { get; set; }
    public bool IsNullable { get; set; }
    public string? DefaultValue { get; set; }
    public bool IsIdentity { get; set; }
    public int? NumericPrecision { get; set; }
    public int? NumericScale { get; set; }
    public int? OrdinalPosition { get; set; }
}

public class IndexInfo
{
    public string IndexName { get; set; } = "";
    public string IndexType { get; set; } = "";
    public bool IsUnique { get; set; }
    public List<string> Columns { get; set; } = new();
}

public class ConstraintInfo
{
    public string ConstraintName { get; set; } = "";
    public string ConstraintType { get; set; } = ""; // PK, FK, UNIQUE, CHECK, DEFAULT
    public List<string> Columns { get; set; } = new();
    public string? ReferencedTable { get; set; }
    public string? ReferencedColumn { get; set; }
    public string? CheckExpression { get; set; }
}

public class TableProperties
{
    public string TableName { get; set; } = "";
    public long RowCount { get; set; }
    public double SizeInMB { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
}

