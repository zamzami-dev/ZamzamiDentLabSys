using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class UserRepository : Repository<User>, IUserRepository
    {
        public UserRepository(ApplicationDbContext context) : base(context) { }

        public async Task<User?> GetByUsernameAsync(int labId, string username)
        {
            return await _dbSet
                .Include(u => u.Lab)
                .FirstOrDefaultAsync(u => u.LabID == labId && u.UserName == username && !u.IsDeleted);
        }

        public async Task<bool> IsUsernameUniqueAsync(int labId, string username, int? excludeId = null)
        {
            var query = _dbSet.Where(u => u.LabID == labId && u.UserName == username && !u.IsDeleted);
            if (excludeId.HasValue)
                query = query.Where(u => u.Id != excludeId.Value);
            return !await query.AnyAsync();
        }
    }
}