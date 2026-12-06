using Application.DTOs;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Interfaces
{
    public interface IBackupService
    {
        Task<BackupResultDto> CreateBackupAsync(string? label = null, CancellationToken cancellationToken = default);
        IReadOnlyList<BackupFileDto> ListBackups();
        bool DeleteBackup(string fileName);
        int CleanupOldBackups(int retentionDays);
        int RetentionDays { get; }
        bool IsEnabled { get; }
    }
}
