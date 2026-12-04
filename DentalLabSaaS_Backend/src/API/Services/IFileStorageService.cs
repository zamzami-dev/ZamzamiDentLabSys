using Microsoft.AspNetCore.Http;
using System.Threading;
using System.Threading.Tasks;

namespace API.Services
{
    public interface IFileStorageService
    {
        Task<string> SaveAsync(IFormFile file, string folder, CancellationToken cancellationToken = default);
        Task DeleteAsync(string folder, string storedFileName, CancellationToken cancellationToken = default);
    }
}
