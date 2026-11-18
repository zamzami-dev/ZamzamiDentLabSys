using Domain.Entities;
using Domain.Interfaces.Repositories;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class ClinicRepository : Repository<Clinic>, IClinicRepository
    {
        public ClinicRepository(ApplicationDbContext context) : base(context) { }

        public async Task<IEnumerable<Clinic>> GetByLabAsync(int labId)
        {
            return await _dbSet
                .Include(c => c.Dentists.Where(d => !d.IsDeleted))
                .Where(c => c.LabID == labId && !c.IsDeleted)
                .OrderBy(c => c.ClinicName)
                .ToListAsync();
        }

        public async Task<Clinic?> GetWithDetailsAsync(int clinicId)
        {
            return await _dbSet
                .Include(c => c.Dentists.Where(d => !d.IsDeleted))
                .Include(c => c.Patients)
                .Include(c => c.Cases.Where(ca => !ca.IsDeleted).OrderByDescending(ca => ca.CreatedAt).Take(10))
                .Include(c => c.Invoices.Where(i => !i.IsDeleted).OrderByDescending(i => i.CreatedAt).Take(5))
                .FirstOrDefaultAsync(c => c.ClinicID == clinicId && !c.IsDeleted);
        }
    }
}