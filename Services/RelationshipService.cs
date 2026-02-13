using System;
using System.Data;
using System.Data.Common;

namespace DatabaseViewer.Services;

public class RelationshipService
{
    private readonly DatabaseService _databaseService;

    public RelationshipService(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task<List<Relationship>> GetRelationshipsAsync(string? tableName = null)
    {
        if (!_databaseService.IsConnected)
            throw new InvalidOperationException("Not connected to database");

        var relationships = new List<Relationship>();
        
        try
        {
            string query;
            if (_databaseService.DatabaseType == DatabaseType.SqlServer)
            {
                if (string.IsNullOrEmpty(tableName))
                {
                    query = @"
                        SELECT 
                            OBJECT_NAME(f.parent_object_id) AS ParentTable,
                            COL_NAME(fc.parent_object_id, fc.parent_column_id) AS ParentColumn,
                            OBJECT_NAME(f.referenced_object_id) AS ChildTable,
                            COL_NAME(fc.referenced_object_id, fc.referenced_column_id) AS ChildColumn,
                            f.name AS ConstraintName
                        FROM sys.foreign_keys AS f
                        INNER JOIN sys.foreign_key_columns AS fc ON f.object_id = fc.constraint_object_id
                        ORDER BY ParentTable, ChildTable";
                }
                else
                {
                    var safeTableName = tableName.Replace("'", "''");
                    query = $@"
                        SELECT 
                            OBJECT_NAME(f.parent_object_id) AS ParentTable,
                            COL_NAME(fc.parent_object_id, fc.parent_column_id) AS ParentColumn,
                            OBJECT_NAME(f.referenced_object_id) AS ChildTable,
                            COL_NAME(fc.referenced_object_id, fc.referenced_column_id) AS ChildColumn,
                            f.name AS ConstraintName
                        FROM sys.foreign_keys AS f
                        INNER JOIN sys.foreign_key_columns AS fc ON f.object_id = fc.constraint_object_id
                        WHERE OBJECT_NAME(f.parent_object_id) = '{safeTableName}' 
                           OR OBJECT_NAME(f.referenced_object_id) = '{safeTableName}'
                        ORDER BY ParentTable, ChildTable";
                }
            }
            else // PostgreSQL
            {
                if (string.IsNullOrEmpty(tableName))
                {
                    query = @"
                        SELECT
                            tc.table_name AS ParentTable,
                            kcu.column_name AS ParentColumn,
                            ccu.table_name AS ChildTable,
                            ccu.column_name AS ChildColumn,
                            tc.constraint_name AS ConstraintName
                        FROM information_schema.table_constraints AS tc
                        JOIN information_schema.key_column_usage AS kcu
                            ON tc.constraint_name = kcu.constraint_name
                        JOIN information_schema.constraint_column_usage AS ccu
                            ON ccu.constraint_name = tc.constraint_name
                        WHERE tc.constraint_type = 'FOREIGN KEY'
                        ORDER BY ParentTable, ChildTable";
                }
                else
                {
                    var safeTableName = tableName.Replace("'", "''");
                    query = $@"
                        SELECT
                            tc.table_name AS ParentTable,
                            kcu.column_name AS ParentColumn,
                            ccu.table_name AS ChildTable,
                            ccu.column_name AS ChildColumn,
                            tc.constraint_name AS ConstraintName
                        FROM information_schema.table_constraints AS tc
                        JOIN information_schema.key_column_usage AS kcu
                            ON tc.constraint_name = kcu.constraint_name
                        JOIN information_schema.constraint_column_usage AS ccu
                            ON ccu.constraint_name = tc.constraint_name
                        WHERE tc.constraint_type = 'FOREIGN KEY' 
                          AND (tc.table_name = '{safeTableName}' 
                           OR ccu.table_name = '{safeTableName}')
                        ORDER BY ParentTable, ChildTable";
                }
            }

            var result = await _databaseService.ExecuteQueryAsync(query);

            foreach (DataRow row in result.Rows)
            {
                relationships.Add(new Relationship
                {
                    ParentTable = row[0].ToString() ?? "",
                    ParentColumn = row[1].ToString() ?? "",
                    ChildTable = row[2].ToString() ?? "",
                    ChildColumn = row[3].ToString() ?? "",
                    ConstraintName = row[4].ToString() ?? ""
                });
            }
        }
        catch (Exception ex)
        {
            // Log the error but return empty list
            // The error will be caught by the calling code if needed
            System.Diagnostics.Debug.WriteLine($"Error loading relationships: {ex.Message}");
        }

        return relationships;
    }
}

public class Relationship
{
    public string ParentTable { get; set; } = "";
    public string ParentColumn { get; set; } = "";
    public string ChildTable { get; set; } = "";
    public string ChildColumn { get; set; } = "";
    public string ConstraintName { get; set; } = "";
}

