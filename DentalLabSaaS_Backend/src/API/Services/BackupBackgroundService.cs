namespace API.Services
{
    /// <summary>
    /// Periodic database backup/retention worker. Configured through the
    /// "Backup" section (Enabled, IntervalMinutes, RetentionDays, Directory).
    /// Failures are logged and never crash the API.
    /// </summary>
    public class BackupBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BackupBackgroundService> _logger;

        public BackupBackgroundService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<BackupBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (bool.TryParse(_configuration["Backup:Enabled"], out var enabled) && !enabled)
            {
                _logger.LogInformation("Automatic database backups are disabled.");
                return;
            }

            var intervalMinutes = int.TryParse(_configuration["Backup:IntervalMinutes"], out var minutes) && minutes > 0
                ? minutes
                : 720;

            // Let the API finish starting and migrations/seeders complete first.
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var backup = scope.ServiceProvider
                        .GetRequiredService<Application.Common.Interfaces.IBackupService>();

                    if (backup.IsEnabled)
                    {
                        var result = await backup.CreateBackupAsync("auto", stoppingToken);
                        if (result.Success)
                        {
                            var removed = backup.CleanupOldBackups(backup.RetentionDays);
                            _logger.LogInformation(
                                "Automatic backup {File} completed; {Removed} expired backup(s) removed.",
                                result.FileName, removed);
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Automatic database backup failed.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }
}
