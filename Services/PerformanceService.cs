using System.Collections.Concurrent;

namespace DatabaseViewer.Services;

public class PerformanceService
{
    private readonly DatabaseService _databaseService;
    private readonly ConcurrentQueue<QueryHistoryItem> _queryHistory = new();
    private readonly object _lock = new object();
    private double _totalQueryTime = 0;
    private int _totalQueries = 0;

    public PerformanceService(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public void RecordQuery(string query, double durationMs)
    {
        lock (_lock)
        {
            _totalQueries++;
            _totalQueryTime += durationMs;
            
            _queryHistory.Enqueue(new QueryHistoryItem
            {
                Query = query.Length > 100 ? query.Substring(0, 100) + "..." : query,
                Duration = durationMs,
                Timestamp = DateTime.Now
            });

            // Keep only last 100 queries
            while (_queryHistory.Count > 100)
            {
                _queryHistory.TryDequeue(out _);
            }
        }
    }

    public List<QueryHistoryItem> GetQueryHistory()
    {
        return _queryHistory.ToList();
    }

    public void ClearHistory()
    {
        lock (_lock)
        {
            while (_queryHistory.TryDequeue(out _)) { }
            _totalQueries = 0;
            _totalQueryTime = 0;
        }
    }

    public async Task<PerformanceMetrics> GetPerformanceMetricsAsync()
    {
        var metrics = new PerformanceMetrics
        {
            AverageQueryTime = _totalQueries > 0 ? _totalQueryTime / _totalQueries : 0,
            TotalQueries = _totalQueries,
            DatabaseSize = 0 // Would need database-specific queries to get actual size
        };

        // Try to get database size
        if (_databaseService.IsConnected)
        {
            try
            {
                string sizeQuery;
                if (_databaseService.DatabaseType == DatabaseType.SqlServer)
                {
                    sizeQuery = @"
                        SELECT SUM(size * 8.0 / 1024) as SizeMB
                        FROM sys.master_files
                        WHERE database_id = DB_ID()";
                }
                else // PostgreSQL
                {
                    sizeQuery = @"
                        SELECT pg_database_size(current_database()) / 1024.0 / 1024.0 as SizeMB";
                }

                var result = await _databaseService.ExecuteQueryAsync(sizeQuery);
                if (result.Rows.Count > 0 && result.Rows[0][0] != DBNull.Value)
                {
                    metrics.DatabaseSize = Convert.ToDouble(result.Rows[0][0]) * 1024 * 1024; // Convert MB to bytes
                }
            }
            catch
            {
                // Ignore errors getting database size
            }
        }

        return metrics;
    }
}

public class QueryHistoryItem
{
    public string Query { get; set; } = "";
    public double Duration { get; set; }
    public DateTime Timestamp { get; set; }
}

public class PerformanceMetrics
{
    public double AverageQueryTime { get; set; }
    public int TotalQueries { get; set; }
    public double DatabaseSize { get; set; }
}

