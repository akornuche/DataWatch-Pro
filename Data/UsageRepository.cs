using Domain;
using Microsoft.Data.Sqlite;

namespace Data;

public class UsageRepository : IUsageRepository
{
    private readonly SQLiteContext _context;

    public UsageRepository(SQLiteContext context)
    {
        _context = context;
    }

    public async Task InsertBatchAsync(IEnumerable<NetworkUsageSample> samples)
    {
        await Task.Run(() =>
        {
            using var transaction = _context.Connection.BeginTransaction();
            using var command = _context.Connection.CreateCommand();
            command.CommandText = @"
                INSERT INTO NetworkUsage (Timestamp, ProcessName, BytesReceived, BytesSent, ProcessId)
                VALUES ($timestamp, $processName, $bytesReceived, $bytesSent, $processId)";

            var timestampParam = command.CreateParameter();
            timestampParam.ParameterName = "$timestamp";
            command.Parameters.Add(timestampParam);

            var processNameParam = command.CreateParameter();
            processNameParam.ParameterName = "$processName";
            command.Parameters.Add(processNameParam);

            var bytesReceivedParam = command.CreateParameter();
            bytesReceivedParam.ParameterName = "$bytesReceived";
            command.Parameters.Add(bytesReceivedParam);

            var bytesSentParam = command.CreateParameter();
            bytesSentParam.ParameterName = "$bytesSent";
            command.Parameters.Add(bytesSentParam);

            var processIdParam = command.CreateParameter();
            processIdParam.ParameterName = "$processId";
            command.Parameters.Add(processIdParam);

            foreach (var sample in samples)
            {
                timestampParam.Value = sample.Timestamp.ToString("O");
                processNameParam.Value = sample.ProcessName;
                bytesReceivedParam.Value = sample.BytesReceived;
                bytesSentParam.Value = sample.BytesSent;
                processIdParam.Value = sample.ProcessId;
                command.ExecuteNonQuery();
            }

            transaction.Commit();
        });
    }

    public async Task<IEnumerable<NetworkUsageSample>> GetRecordsAsync(DateTime start, DateTime end)
    {
        return await Task.Run(() =>
        {
            var results = new List<NetworkUsageSample>();
            using var command = _context.Connection.CreateCommand();
            command.CommandText = @"
                SELECT Timestamp, ProcessName, BytesReceived, BytesSent, ProcessId
                FROM NetworkUsage
                WHERE Timestamp >= $start AND Timestamp <= $end
                ORDER BY Timestamp";

            command.Parameters.AddWithValue("$start", start.ToString("O"));
            command.Parameters.AddWithValue("$end", end.ToString("O"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new NetworkUsageSample(
                    DateTime.Parse(reader.GetString(0)),
                    reader.GetString(1),
                    reader.GetInt64(2),
                    reader.GetInt64(3),
                    reader.GetInt32(4)));
            }

            return results;
        });
    }

    public async Task<IEnumerable<DailyUsageStats>> GetDailyStatsByAppAsync(DateTime start, DateTime end)
    {
        return await Task.Run(() =>
        {
            var results = new List<DailyUsageStats>();
            using var command = _context.Connection.CreateCommand();
            command.CommandText = @"
                SELECT ProcessName, DATE(Timestamp) as Date,
                       SUM(BytesReceived) as TotalReceived, SUM(BytesSent) as TotalSent
                FROM NetworkUsage
                WHERE Timestamp >= $start AND Timestamp <= $end
                GROUP BY ProcessName, DATE(Timestamp)
                ORDER BY Date DESC, ProcessName";

            command.Parameters.AddWithValue("$start", start.ToString("O"));
            command.Parameters.AddWithValue("$end", end.ToString("O"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new DailyUsageStats(
                    reader.GetString(0),
                    DateTime.Parse(reader.GetString(1)),
                    reader.GetInt64(2),
                    reader.GetInt64(3)));
            }

            return results;
        });
    }
    
    /// <summary>
    /// Delete records older than the specified number of hours (data retention policy)
    /// </summary>
    public async Task<int> CleanupOldRecordsAsync(int retentionHours)
    {
        return await Task.Run(() =>
        {
            using var command = _context.Connection.CreateCommand();
            var cutoff = DateTime.UtcNow.AddHours(-retentionHours);
            command.CommandText = "DELETE FROM NetworkUsage WHERE Timestamp < $cutoff";
            command.Parameters.AddWithValue("$cutoff", cutoff.ToString("O"));
            return command.ExecuteNonQuery();
        });
    }
    
    /// <summary>
    /// Get top bandwidth users for the specified time period
    /// </summary>
    public async Task<IEnumerable<TopUserStats>> GetTopUsersAsync(DateTime start, DateTime end, int count)
    {
        return await Task.Run(() =>
        {
            var results = new List<TopUserStats>();
            using var command = _context.Connection.CreateCommand();
            command.CommandText = @"
                SELECT ProcessName,
                       SUM(BytesReceived) as TotalReceived, 
                       SUM(BytesSent) as TotalSent,
                       SUM(BytesReceived + BytesSent) as TotalBytes
                FROM NetworkUsage
                WHERE Timestamp >= $start AND Timestamp <= $end
                GROUP BY ProcessName
                ORDER BY TotalBytes DESC
                LIMIT $count";

            command.Parameters.AddWithValue("$start", start.ToString("O"));
            command.Parameters.AddWithValue("$end", end.ToString("O"));
            command.Parameters.AddWithValue("$count", count);

            using var reader = command.ExecuteReader();
            int rank = 1;
            while (reader.Read())
            {
                results.Add(new TopUserStats(
                    reader.GetString(0),
                    reader.GetInt64(1),
                    reader.GetInt64(2),
                    reader.GetInt64(3)) { Rank = rank++ });
            }

            // Calculate percent of total
            long grandTotal = results.Sum(r => r.TotalBytes);
            if (grandTotal > 0)
            {
                results = results.Select(r => r with { PercentOfTotal = (double)r.TotalBytes / grandTotal * 100 }).ToList();
            }

            return results;
        });
    }
    
    /// <summary>
    /// Get hourly aggregated stats for the specified time period
    /// </summary>
    public async Task<IEnumerable<HourlyUsageStats>> GetHourlyStatsAsync(DateTime start, DateTime end)
    {
        return await Task.Run(() =>
        {
            var results = new List<HourlyUsageStats>();
            using var command = _context.Connection.CreateCommand();
            command.CommandText = @"
                SELECT strftime('%Y-%m-%d %H:00:00', Timestamp) as Hour,
                       SUM(BytesReceived) as TotalReceived, 
                       SUM(BytesSent) as TotalSent
                FROM NetworkUsage
                WHERE Timestamp >= $start AND Timestamp <= $end
                GROUP BY Hour
                ORDER BY Hour";

            command.Parameters.AddWithValue("$start", start.ToString("O"));
            command.Parameters.AddWithValue("$end", end.ToString("O"));

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                results.Add(new HourlyUsageStats(
                    DateTime.Parse(reader.GetString(0)),
                    reader.GetInt64(1),
                    reader.GetInt64(2)));
            }

            return results;
        });
    }
    
    /// <summary>
    /// Get weekly summary report
    /// </summary>
    public async Task<WeeklyReport> GetWeeklyReportAsync()
    {
        var end = DateTime.UtcNow;
        var start = end.AddDays(-7);
        
        var dailyStats = await GetDailyStatsByAppAsync(start, end);
        var topUsers = await GetTopUsersAsync(start, end, 10);
        var hourlyStats = await GetHourlyStatsAsync(start, end);
        
        var totalDownload = dailyStats.Sum(s => s.TotalBytesReceived);
        var totalUpload = dailyStats.Sum(s => s.TotalBytesSent);
        var peakHour = hourlyStats.OrderByDescending(h => h.TotalBytesReceived + h.TotalBytesSent).FirstOrDefault();
        
        return new WeeklyReport(
            start,
            end,
            totalDownload,
            totalUpload,
            topUsers.ToList(),
            peakHour?.Hour ?? DateTime.MinValue);
    }
}