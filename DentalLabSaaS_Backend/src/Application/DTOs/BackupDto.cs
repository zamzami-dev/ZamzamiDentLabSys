using System;

namespace Application.DTOs
{
    public class BackupFileDto
    {
        public string FileName { get; set; } = string.Empty;
        public long SizeBytes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class BackupResultDto
    {
        public bool Success { get; set; }
        public string? FileName { get; set; }
        public long SizeBytes { get; set; }
        public DateTime? CreatedAt { get; set; }
        public string? Message { get; set; }
    }
}
