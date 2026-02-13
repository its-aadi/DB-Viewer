using System.Data;
using System.Data.Common;
using System.Linq;

namespace DatabaseViewer.Services;

/// <summary>
/// Generic database service that works with any database type through providers
/// </summary>
public class DatabaseService
{
    private string? _connectionString;
    private DatabaseType _databaseType = DatabaseType.SqlServer;
    private IDatabaseProvider? _provider;

    /// <summary>
    /// Sets the connection string and database type, creating the appropriate provider
    /// </summary>
    public void SetConnectionString(string? connectionString, DatabaseType databaseType = DatabaseType.SqlServer)
    {
        _connectionString = connectionString;
        _databaseType = connectionString != null ? databaseType : DatabaseType.SqlServer;
        _provider = connectionString != null ? DatabaseProviderFactory.CreateProvider(_databaseType) : null;
    }

    /// <summary>
    /// Gets the current database type
    /// </summary>
    public DatabaseType DatabaseType => _databaseType;

    /// <summary>
    /// Indicates whether a connection is established
    /// </summary>
    public bool IsConnected => !string.IsNullOrEmpty(_connectionString) && _provider != null;

    /// <summary>
    /// Gets the current database provider
    /// </summary>
    public IDatabaseProvider Provider
    {
        get
        {
            if (_provider == null)
                throw new InvalidOperationException("Connection string not set");
            return _provider;
        }
    }

    /// <summary>
    /// Gets the current connection string
    /// </summary>
    public string? GetConnectionString()
    {
        return _connectionString;
    }

    /// <summary>
    /// Gets all tables from the database
    /// </summary>
    public async Task<List<string>> GetTablesAsync()
    {
        ValidateConnection();

        var tables = new List<string>();

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync();

        var query = Provider.GetTablesQuery();
        using var command = Provider.CreateCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            tables.Add(reader.GetString(0));
        }

        return tables;
    }

    /// <summary>
    /// Gets paginated table data with optional sorting and filtering
    /// </summary>
    public async Task<DataTable> GetTableDataAsync(string tableName, int pageNumber, int pageSize,
        string? sortColumn = null, string? sortDirection = null, string? filterColumn = null, string? filterValue = null)
    {
        ValidateConnection();
        ValidateTableName(tableName);

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync();

        var safeTableName = Provider.SanitizeIdentifier(tableName);
        var safeSortColumn = string.IsNullOrEmpty(sortColumn) ? null : Provider.SanitizeIdentifier(sortColumn);
        var safeFilterColumn = string.IsNullOrEmpty(filterColumn) ? null : Provider.SanitizeIdentifier(filterColumn);

        // If no sort column is specified, get the first column for ordering
        if (string.IsNullOrEmpty(safeSortColumn))
        {
            var columns = await GetTableColumnsAsync(tableName);
            if (columns.Count > 0)
            {
                safeSortColumn = Provider.SanitizeIdentifier(columns[0]);
            }
            else
            {
                throw new InvalidOperationException("Table has no columns");
            }
        }

        var sortDir = sortDirection == "desc" ? "desc" : "asc";

        // Build the paginated query
        var query = Provider.BuildPaginatedQuery(
            safeTableName,
            safeSortColumn,
            sortDir,
            pageNumber,
            pageSize,
            safeFilterColumn,
            filterValue,
            out var filterParameter);

        using var command = Provider.CreateCommand(query, connection);

        // Add filter parameter if present
        if (filterParameter != null)
        {
            command.Parameters.Add(filterParameter);
        }

        // Execute query and fill DataTable
        using var adapter = Provider.CreateDataAdapter(command);
        var dataTable = new DataTable();
        adapter.Fill(dataTable);

        // Remove the RowNum column from SQL Server results if present
        if (dataTable.Columns.Contains("RowNum"))
        {
            dataTable.Columns.Remove("RowNum");
        }

        return dataTable;
    }

    /// <summary>
    /// Gets the total row count for a table with optional filtering
    /// </summary>
    public async Task<int> GetTableRowCountAsync(string tableName, string? filterColumn = null, string? filterValue = null)
    {
        ValidateConnection();
        ValidateTableName(tableName);

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync();

        var safeTableName = Provider.SanitizeIdentifier(tableName);
        var safeFilterColumn = string.IsNullOrEmpty(filterColumn) ? null : Provider.SanitizeIdentifier(filterColumn);

        // Build the count query
        var query = Provider.BuildCountQuery(
            safeTableName,
            safeFilterColumn,
            filterValue,
            out var filterParameter);

        using var command = Provider.CreateCommand(query, connection);

        // Add filter parameter if present
        if (filterParameter != null)
        {
            command.Parameters.Add(filterParameter);
        }

        var result = await command.ExecuteScalarAsync();
        return Convert.ToInt32(result);
    }

    /// <summary>
    /// Gets all column names for a table
    /// </summary>
    public async Task<List<string>> GetTableColumnsAsync(string tableName)
    {
        ValidateConnection();
        ValidateTableName(tableName);

        var columns = new List<string>();

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync();

        var safeTableName = Provider.SanitizeIdentifier(tableName);
        var query = Provider.GetTableColumnsQuery();

        using var command = Provider.CreateCommand(query, connection);
        Provider.AddParameter(command, "@TableName", safeTableName);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        return columns;
    }

    /// <summary>
    /// Gets column names and their data types for a table
    /// </summary>
    public async Task<Dictionary<string, string>> GetTableColumnTypesAsync(string tableName)
    {
        ValidateConnection();
        ValidateTableName(tableName);

        var columnTypes = new Dictionary<string, string>();

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync();

        var safeTableName = Provider.SanitizeIdentifier(tableName);
        var query = Provider.GetTableColumnTypesQuery();

        using var command = Provider.CreateCommand(query, connection);
        Provider.AddParameter(command, "@TableName", safeTableName);

        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var columnName = reader.GetString(0);
            var dataType = reader.GetString(1);
            columnTypes[columnName] = dataType;
        }

        return columnTypes;
    }

    /// <summary>
    /// Executes a custom SQL query and returns results
    /// </summary>
    public async Task<DataTable> ExecuteQueryAsync(string sqlQuery, CancellationToken cancellationToken = default)
    {
        ValidateConnection();

        if (string.IsNullOrWhiteSpace(sqlQuery))
            throw new ArgumentException("SQL query cannot be empty", nameof(sqlQuery));

        // Strict validation - only allow SELECT queries
        var normalizedQuery = System.Text.RegularExpressions.Regex.Replace(
            sqlQuery, 
            @"(--.*?$|/\*.*?\*/)", 
            "", 
            System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        
        normalizedQuery = System.Text.RegularExpressions.Regex.Replace(normalizedQuery, @"\s+", " ").Trim();
        var upperQuery = normalizedQuery.ToUpper();

        // Must start with SELECT
        if (!System.Text.RegularExpressions.Regex.IsMatch(upperQuery, @"^\s*SELECT\s+"))
        {
            throw new InvalidOperationException("Only SELECT queries are allowed. The query must start with SELECT.");
        }

        // Block all dangerous keywords
        var dangerousKeywords = new[] 
        { 
            "CREATE", "INSERT", "UPDATE", "DELETE", "DROP", "TRUNCATE", 
            "ALTER", "EXEC", "EXECUTE", "MERGE", "REPLACE", "GRANT", 
            "REVOKE", "DENY", "BACKUP", "RESTORE", "BULK", "COPY"
        };

        foreach (var keyword in dangerousKeywords)
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(upperQuery, @"\b" + keyword + @"\b"))
            {
                throw new InvalidOperationException($"Only SELECT queries are allowed. The keyword '{keyword}' is not permitted.");
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        using var connection = Provider.CreateConnection(_connectionString!);
        await connection.OpenAsync(cancellationToken);

        using var command = Provider.CreateCommand(sqlQuery, connection);
        command.CommandTimeout = 30; // 30 second timeout

        // Try to set cancellation token on command if supported
        if (command is System.Data.Common.DbCommand dbCommand)
        {
            // For SQL Server and PostgreSQL, cancellation is handled at the connection level
            // We'll use Task.Run with cancellation to allow UI responsiveness
        }

        using var adapter = Provider.CreateDataAdapter(command);
        var dataTable = new DataTable();
        
        // Fill with cancellation support - this allows UI to cancel but won't stop the DB operation
        // For true cancellation, we'd need provider-specific implementations
        await Task.Run(() => 
        {
            cancellationToken.ThrowIfCancellationRequested();
            adapter.Fill(dataTable);
        }, cancellationToken);

        return dataTable;
    }

    /// <summary>
    /// Determines if a column is likely to contain image data
    /// </summary>
    public bool IsImageColumn(string columnName, string? dataType)
    {
        if (string.IsNullOrEmpty(dataType))
            return false;

        var lowerColumnName = columnName.ToLower();

        // Check if data type is binary/image type
        var isBinaryType = Provider.IsImageDataType(dataType);

        // Check if column name suggests it's an image
        var isImageName = lowerColumnName.Contains("image") ||
                         lowerColumnName.Contains("photo") ||
                         lowerColumnName.Contains("picture") ||
                         lowerColumnName.Contains("img") ||
                         lowerColumnName.Contains("pic") ||
                         lowerColumnName.Contains("avatar") ||
                         lowerColumnName.Contains("logo");

        return isBinaryType || isImageName;
    }

    /// <summary>
    /// Validates that a connection is established
    /// </summary>
    private void ValidateConnection()
    {
        if (string.IsNullOrEmpty(_connectionString))
            throw new InvalidOperationException("Connection string not set");

        if (_provider == null)
            throw new InvalidOperationException("Database provider not initialized");
    }

    /// <summary>
    /// Validates that a table name is provided
    /// </summary>
    private void ValidateTableName(string tableName)
    {
        if (string.IsNullOrEmpty(tableName))
            throw new ArgumentException("Table name cannot be empty", nameof(tableName));
    }
}
