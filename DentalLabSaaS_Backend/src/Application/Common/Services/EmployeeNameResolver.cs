using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Application.Common.Services
{
    /// <summary>
    /// Resolves employee display names for salary and custody records. Salary payments
    /// carry an explicit <see cref="EmployeeType"/>; legacy custody rows only have an id,
    /// so the combined lookup checks users first and lets technicians win collisions.
    /// </summary>
    public static class EmployeeNameResolver
    {
        public static async Task<Dictionary<int, string>> GetNamesAsync(IUnitOfWork unitOfWork, int labId)
        {
            var names = await GetUserNamesAsync(unitOfWork, labId);
            foreach (var pair in await GetTechnicianNamesAsync(unitOfWork, labId))
                names[pair.Key] = pair.Value;

            return names;
        }

        public static async Task<Dictionary<int, string>> GetUserNamesAsync(IUnitOfWork unitOfWork, int labId)
        {
            var names = new Dictionary<int, string>();
            var users = await unitOfWork.Repository<User>().FindAsync(u => u.LabID == labId && !u.IsDeleted);
            foreach (var user in users)
                names[user.Id] = string.IsNullOrWhiteSpace(user.FullName)
                    ? user.UserName ?? $"User {user.Id}"
                    : user.FullName;

            return names;
        }

        public static async Task<Dictionary<int, string>> GetTechnicianNamesAsync(IUnitOfWork unitOfWork, int labId)
        {
            var names = new Dictionary<int, string>();
            var technicians = await unitOfWork.Repository<Technician>()
                .FindAsync(t => t.LabID == labId && !t.IsDeleted);
            foreach (var tech in technicians)
                names[tech.TechnicianID] = $"{tech.FirstName} {tech.LastName}".Trim();

            return names;
        }

        public static async Task<string?> ResolveAsync(
            IUnitOfWork unitOfWork, int labId, EmployeeType type, int employeeId)
        {
            if (type == EmployeeType.Technician)
            {
                var technician = await unitOfWork.Repository<Technician>().GetByIdAsync(employeeId);
                if (technician == null || technician.IsDeleted || technician.LabID != labId) return null;
                return $"{technician.FirstName} {technician.LastName}".Trim();
            }

            var user = await unitOfWork.Repository<User>().GetByIdAsync(employeeId);
            if (user == null || user.IsDeleted || user.LabID != labId) return null;
            return string.IsNullOrWhiteSpace(user.FullName) ? user.UserName ?? $"User {user.Id}" : user.FullName;
        }
    }
}
