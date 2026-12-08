using Application.Common.Security;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

namespace Infrastructure.Repositories
{
    public class UserRepository : Repository<User>, IUserRepository
    {
        private readonly ICurrentUserService _currentUser;

        public UserRepository(ApplicationDbContext context, ICurrentUserService currentUser) : base(context)
        {
            _currentUser = currentUser;
        }

        public async Task<User?> GetByUsernameAsync(int labId, string username)
        {
            return await _dbSet
                .Include(u => u.Lab)
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.LabID == labId && u.UserName == username && !u.IsDeleted);
        }

        public async Task<User?> GetByIdWithRoleAsync(int id)
        {
            return await _dbSet
                .Include(u => u.Lab)
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
        }

        public async Task<IEnumerable<User>> GetByLabAsync(int labId)
        {
            return await _dbSet
                .Include(u => u.Lab)
                .Include(u => u.Role)
                .Where(u => u.LabID == labId && !u.IsDeleted)
                .OrderBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<bool> IsUsernameUniqueAsync(int labId, string username, int? excludeId = null)
        {
            var query = _dbSet.Where(u => u.LabID == labId && u.UserName == username && !u.IsDeleted);
            if (excludeId.HasValue)
                query = query.Where(u => u.Id != excludeId.Value);
            return !await query.AnyAsync();
        }

        public async Task<List<string>> GetRolePermissionsAsync(int roleId)
        {
            return await _context.RoleClaims
                .Where(c => c.RoleId == roleId && c.ClaimType == PermissionCatalog.ClaimType)
                .Select(c => c.ClaimValue)
                .ToListAsync();
        }

        public async Task<Dictionary<int, List<string>>> GetAllRolePermissionsAsync()
        {
            var claims = await _context.RoleClaims
                .Where(c => c.ClaimType == PermissionCatalog.ClaimType)
                .ToListAsync();

            return claims
                .GroupBy(c => c.RoleId)
                .ToDictionary(g => g.Key, g => g.Select(c => c.ClaimValue).ToList());
        }

        public async Task ReplaceRolePermissionsAsync(int roleId, IEnumerable<string> permissions)
        {
            var existing = await _context.RoleClaims
                .Where(c => c.RoleId == roleId && c.ClaimType == PermissionCatalog.ClaimType)
                .ToListAsync();

            var oldPermissions = existing
                .Select(c => c.ClaimValue ?? string.Empty)
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .OrderBy(value => value)
                .ToList();

            var newPermissions = permissions
                .Where(value => !string.IsNullOrWhiteSpace(value))
                .Select(value => value.Trim())
                .Distinct()
                .OrderBy(value => value)
                .ToList();

            _context.RoleClaims.RemoveRange(existing);

            foreach (var permission in newPermissions)
            {
                _context.RoleClaims.Add(new IdentityRoleClaim<int>
                {
                    RoleId = roleId,
                    ClaimType = PermissionCatalog.ClaimType,
                    ClaimValue = permission
                });
            }

            // Role claims are not an EF Domain entity. Preserve a field-level
            // audit record for permission grants/revocations explicitly.
            if (!oldPermissions.SequenceEqual(newPermissions))
            {
                _context.AuditLogs.Add(new AuditLog
                {
                    LabID = _currentUser.LabId ?? 0,
                    TableName = "RolePermissions",
                    RecordID = roleId,
                    Action = AuditAction.UPDATE,
                    ChangedByUserID = _currentUser.UserId,
                    ChangedAt = DateTime.UtcNow,
                    OldValues = JsonSerializer.Serialize(new { permissions = oldPermissions }),
                    NewValues = JsonSerializer.Serialize(new { permissions = newPermissions })
                });
            }
        }
    }
}
