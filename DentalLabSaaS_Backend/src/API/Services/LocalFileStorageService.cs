using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace API.Services
{
    public class LocalFileStorageService : IFileStorageService
    {
        private const string UploadsRoot = "uploads";

        private readonly IWebHostEnvironment _environment;

        public LocalFileStorageService(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public async Task<string> SaveAsync(IFormFile file, string folder, CancellationToken cancellationToken = default)
        {
            if (file == null || file.Length == 0)
                throw new InvalidOperationException("The uploaded file is empty.");

            var extension = Path.GetExtension(file.FileName);
            if (extension.Length > 20)
                extension = extension[..20];

            var storedFileName = $"{Guid.NewGuid():N}{extension}";
            var directory = Path.Combine(GetRootPath(), folder);
            Directory.CreateDirectory(directory);

            var fullPath = Path.Combine(directory, storedFileName);
            await using var stream = new FileStream(fullPath, FileMode.CreateNew);
            await file.CopyToAsync(stream, cancellationToken);

            return storedFileName;
        }

        public Task DeleteAsync(string folder, string storedFileName, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(storedFileName))
                return Task.CompletedTask;

            // Guard against path traversal in stored names coming from the database.
            var safeName = Path.GetFileName(storedFileName);
            var fullPath = Path.Combine(GetRootPath(), folder, safeName);

            if (File.Exists(fullPath))
                File.Delete(fullPath);

            return Task.CompletedTask;
        }

        private string GetRootPath() =>
            Path.Combine(_environment.ContentRootPath, "wwwroot", UploadsRoot);
    }
}
