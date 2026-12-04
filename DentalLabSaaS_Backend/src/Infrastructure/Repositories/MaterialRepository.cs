using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class MaterialRepository : Repository<Material>, IMaterialRepository
    {
        public MaterialRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IEnumerable<Material>> GetLowStockAsync(int labId)
        {
            return await _dbSet
                .Include(m => m.Supplier)
                .Include(m => m.UnitEntity)
                .Where(m => m.LabID == labId && m.QtyOnHand <= m.MinStockLevel && !m.IsDeleted)
                .OrderBy(m => m.QtyOnHand)
                .ToListAsync();
        }

        public async Task<IEnumerable<Material>> GetByLabAsync(int labId)
        {
            return await _dbSet
                .Include(m => m.Supplier)
                .Include(m => m.UnitEntity)
                .Where(m => m.LabID == labId && !m.IsDeleted)
                .OrderBy(m => m.MaterialName)
                .ToListAsync();
        }

        public async Task<Material?> GetByNameAsync(int labId, string name)
        {
            return await _dbSet
                .FirstOrDefaultAsync(m => m.LabID == labId && m.MaterialName == name && !m.IsDeleted);
        }
    }
}