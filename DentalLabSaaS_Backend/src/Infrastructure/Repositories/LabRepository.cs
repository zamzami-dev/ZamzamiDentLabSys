using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class LabRepository : Repository<Lab>, ILabRepository
    {
        public LabRepository(ApplicationDbContext context) : base(context) { }

        public async Task<Lab?> GetByCodeAsync(string code)
        {
            return await _dbSet.FirstOrDefaultAsync(l => l.LabCode == code && !l.IsDeleted);
        }

        public async Task<bool> IsCodeUniqueAsync(string code, int? excludeId = null)
        {
            var query = _dbSet.Where(l => l.LabCode == code && !l.IsDeleted);
            if (excludeId.HasValue)
                query = query.Where(l => l.LabID != excludeId.Value);
            return !await query.AnyAsync();
        }
    }
}