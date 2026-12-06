using Application.Common.Interfaces;
using Application.DTOs;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Infrastructure.Services
{
    /// <summary>
    /// Runs native SQL Server backups (BACKUP DATABASE ... WITH INIT) into a configured
    /// directory and manages retention. Works with LocalDB because the SQL instance and
    /// the API process run under the same Windows account in development.
    /// </summary>
    public class SqlBackupService : IBackupService
    {
        private readonly ApplicationDbContext _db;
        private readonly ILogger<SqlBackupService> _logger;
        private readonly string _directory;

        public SqlBackupService(
            ApplicationDbContext db,
            IConfiguration configuration,
            ILogger<SqlBackupService> logger)
        {
            _db = db;
            _logger = logger;

            var configured = configuration["Backup:Directory"];
            _directory = string.IsNullOrWhiteSpace(configured)
                ? Path.Combine(AppContext.BaseDirectory, "backups")
                : (Path.IsPathRooted(configured)
                    ? configured
                    : Path.Combine(AppContext.BaseDirectory, configured));
            _directory = Path.GetFullPath(_directory);

            IsEnabled = !bool.TryParse(configuration["Backup:Enabled"], out var enabled) || enabled;
            RetentionDays = int.TryParse(configuration["Backup:RetentionDays"], out var days) && days > 0
                ? days
                : 14;
        }

        public bool IsEnabled { get; }
        public int RetentionDays { get; }

        public async Task<BackupResultDto> CreateBackupAsync(
            string? label = null, CancellationToken cancellationToken = default)
        {
            try
            {
                Directory.CreateDirectory(_directory);

                var connection = _db.Database.GetDbConnection();
                var databaseName = connection.Database;
                if (string.IsNullOrWhiteSpace(databaseName))
                    return new BackupResultDto { Success = false, Message = "Database name could not be resolved." };

                var safeLabel = string.IsNullOrWhiteSpace(label)
                    ? string.Empty
                    : "_" + Regex.Replace(label.Trim(), "[^A-Za-z0-9_-]", string.Empty);
                var fileName = $"{Sanitize(databaseName)}_{DateTime.UtcNow:yyyyMMdd_HHmmss}{safeLabel}.bak";
                var fullPath = Path.Combine(_directory, fileName);

                var escapedDb = databaseName.Replace("]", "]]");
                var escapedPath = fullPath.Replace("'", "''");
                var sql = $"BACKUP DATABASE [{escapedDb}] TO DISK = N'{escapedPath}' WITH INIT, STATS = 25";

                var wasClosed = connection.State != System.Data.ConnectionState.Open;
                if (wasClosed)
                    await connection.OpenAsync(cancellationToken);

                try
                {
                    await using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.CommandTimeout = 600;
                    await command.ExecuteNonQueryAsync(cancellationToken);
                }
                finally
                {
                    if (wasClosed)
                        await connection.CloseAsync();
                }

                var info = new FileInfo(fullPath);
                _logger.LogInformation("Database backup created: {File} ({Size} bytes)", fullPath, info.Length);

                return new BackupResultDto
                {
                    Success = true,
                    FileName = fileName,
                    SizeBytes = info.Exists ? info.Length : 0,
                    CreatedAt = info.Exists ? info.LastWriteTimeUtc : DateTime.UtcNow
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database backup failed.");
                return new BackupResultDto { Success = false, Message = ex.Message };
            }
        }

        public IReadOnlyList<BackupFileDto> ListBackups()
        {
            if (!Directory.Exists(_directory)) return Array.Empty<BackupFileDto>();

            return Directory.EnumerateFiles(_directory, "*.bak")
                .Select(path => new FileInfo(path))
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .Select(f => new BackupFileDto
                {
                    FileName = f.Name,
                    SizeBytes = f.Length,
                    CreatedAt = f.LastWriteTimeUtc
                })
                .ToList();
        }

        public bool DeleteBackup(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) ||
                !string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
                return false;

            var fullPath = Path.Combine(_directory, fileName);
            if (!File.Exists(fullPath)) return false;

            File.Delete(fullPath);
            _logger.LogInformation("Database backup deleted: {File}", fullPath);
            return true;
        }

        public int CleanupOldBackups(int retentionDays)
        {
            if (!Directory.Exists(_directory) || retentionDays <= 0) return 0;

            var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
            var removed = 0;
            foreach (var file in Directory.EnumerateFiles(_directory, "*.bak"))
            {
                try
                {
                    var info = new FileInfo(file);
                    if (info.LastWriteTimeUtc >= cutoff) continue;
                    info.Delete();
                    removed++;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not delete old backup {File}", file);
                }
            }

            return removed;
        }

        private static string Sanitize(string value)
        {
            var sanitized = Regex.Replace(value, "[^A-Za-z0-9_-]", "_");
            return string.IsNullOrWhiteSpace(sanitized) ? "DentalLab" : sanitized;
        }
    }
}
