using System.Data;
using System.Data.Common;

namespace DatabaseViewer.Services;

/// <summary>
/// Generic interface for database-specific operations
/// </summary>
public interface IDatabaseProvider
{
    /// <summary>
    /// Creates a database connection
    /// </summary>
    DbConnection CreateConnection(string connectionString);

    /// <summary>
    /// Creates a database command
    /// </summary>
    DbCommand CreateCommand(string query, DbConnection connection);

    /// <summary>
    /// Escapes an identifier (table name, column name, etc.)
    /// </summary>
    string EscapeIdentifier(string identifier);

    /// <summary>
    /// Sanitizes an identifier to prevent SQL injection
    /// </summary>
    string SanitizeIdentifier(string identifier);

    /// <summary>
    /// Gets the query to retrieve all tables
    /// </summary>
    string GetTablesQuery();

    /// <summary>
    /// Gets the query to retrieve columns for a table
    /// </summary>
    string GetTableColumnsQuery();

    /// <summary>
    /// Gets the query to retrieve column types for a table
    /// </summary>
    string GetTableColumnTypesQuery();

    /// <summary>
    /// Builds a paginated query with sorting and filtering
    /// </summary>
    string BuildPaginatedQuery(string tableName, string sortColumn, string sortDirection, 
        int pageNumber, int pageSize, string? filterColumn, string? filterValue, out DbParameter? filterParameter);

    /// <summary>
    /// Builds a count query with optional filtering
    /// </summary>
    string BuildCountQuery(string tableName, string? filterColumn, string? filterValue, out DbParameter? filterParameter);

    /// <summary>
    /// Creates a data adapter for the database
    /// </summary>
    DbDataAdapter CreateDataAdapter(DbCommand command);

    /// <summary>
    /// Adds a parameter to a command
    /// </summary>
    void AddParameter(DbCommand command, string parameterName, object value);

    /// <summary>
    /// Gets the like operator for case-insensitive search
    /// </summary>
    string GetLikeOperator();

    /// <summary>
    /// Checks if a data type represents an image/binary column
    /// </summary>
    bool IsImageDataType(string dataType);

    /// <summary>
    /// Gets the query to retrieve detailed column schema for a table
    /// Returns: ColumnName, DataType, MaxLength, IsNullable, DefaultValue, IsIdentity, NumericPrecision, NumericScale, OrdinalPosition
    /// </summary>
    string GetTableSchemaQuery();

    /// <summary>
    /// Gets the query to retrieve indexes for a table
    /// Returns: IndexName, ColumnName, IndexType, IsUnique
    /// </summary>
    string GetTableIndexesQuery();

    /// <summary>
    /// Gets the query to retrieve constraints for a table
    /// Returns: ConstraintName, ConstraintType, ColumnName, ReferencedTable, ReferencedColumn, CheckExpression
    /// </summary>
    string GetTableConstraintsQuery();

    /// <summary>
    /// Gets the query to retrieve table properties
    /// Returns: RowCount, SizeInMB, CreatedDate, ModifiedDate
    /// </summary>
    string GetTablePropertiesQuery();

    /// <summary>
    /// Generates CREATE TABLE DDL script for a table
    /// </summary>
    string GenerateTableDDL(string tableName, List<ColumnSchema> schema, List<IndexInfo> indexes, List<ConstraintInfo> constraints, DatabaseType databaseType);
}

