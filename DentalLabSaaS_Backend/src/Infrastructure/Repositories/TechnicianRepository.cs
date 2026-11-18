using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class TechnicianRepository : Repository<Technician>, ITechnicianRepository
    {
        public TechnicianRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IEnumerable<Technician>> GetByLabAsync(int labId)
        {
            return await _dbSet
                .Include(t => t.CaseSteps)
                .Where(t => t.LabID == labId && !t.IsDeleted)
                .OrderBy(t => t.FirstName)
                .ToListAsync();
        }

        public async Task<IEnumerable<Technician>> GetActiveAsync(int labId)
        {
            return await _dbSet
                .Where(t => t.LabID == labId && t.IsActive && !t.IsDeleted)
                .OrderBy(t => t.FirstName)
                .ToListAsync();
        }
    }
}