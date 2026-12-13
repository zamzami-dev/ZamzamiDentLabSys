using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Infrastructure.Tests;

/// <summary>
/// Exercises the audit pipeline in <see cref="ApplicationDbContext.SaveChangesAsync"/>
/// against a real (throw-away) SQL Server LocalDB database. EF Core InMemory is not
/// available in the offline package source, so a unique database per test is used and
/// dropped in cleanup.
/// </summary>
[TestClass]
public class AuditTrailTests
{
    private string _databaseName = string.Empty;
    private ApplicationDbContext _context = null!;
    private FakeCurrentUser _currentUser = null!;

    private sealed class FakeCurrentUser : ICurrentUserService
    {
        public int? UserId { get; set; } = 99;
        public int? LabId { get; set; } = 10;
        public int? LinkedEntityId => null;
        public string? LinkedEntityType => null;
        public string? RoleName => "LabAdmin";
        public string? UserName => "tester";
        public bool IsAuthenticated => true;
        public Task<bool> HasPermissionAsync(string permission) => Task.FromResult(true);
    }

    private sealed class FixedDateTimeService : IDateTimeService
    {
        public DateTime Now => UtcNow;
        public DateTime UtcNow { get; } = new(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc);
    }

    [TestInitialize]
    public void Initialize()
    {
        _databaseName = $"DentalLabSaaS_AuditTests_{Guid.NewGuid():N}";
        _currentUser = new FakeCurrentUser();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(
                $@"Server=(localdb)\MSSQLLocalDB;Database={_databaseName};" +
                "Integrated Security=True;TrustServerCertificate=True")
            .Options;

        _context = new ApplicationDbContext(options, _currentUser, new FixedDateTimeService());
        _context.Database.Migrate();
    }

    [TestCleanup]
    public void Cleanup()
    {
        try
        {
            _context.Database.EnsureDeleted();
        }
        finally
        {
            _context.Dispose();
        }
    }

    private async Task<Lab> SeedLabAsync()
    {
        var lab = new Lab { LabCode = "LAB1", LabName = "Test Lab", OwnerName = "Owner" };
        _context.Labs.Add(lab);
        await _context.SaveChangesAsync();
        return lab;
    }

    private async Task<Clinic> SeedClinicAsync(Lab lab)
    {
        var clinic = new Clinic { LabID = lab.LabID, ClinicName = "Smile Clinic" };
        _context.Clinics.Add(clinic);
        await _context.SaveChangesAsync();
        return clinic;
    }

    [TestMethod]
    public async Task Insert_Clinic_Writes_Insert_Audit_Log()
    {
        var lab = await SeedLabAsync();
        var clinic = await SeedClinicAsync(lab);

        var log = await _context.AuditLogs.SingleAsync(l => l.TableName == "Clinics");

        Assert.AreEqual(AuditAction.INSERT, log.Action);
        Assert.AreEqual(clinic.ClinicID, log.RecordID);
        Assert.AreEqual(lab.LabID, log.LabID);
        Assert.AreEqual(99, log.ChangedByUserID);
        Assert.AreEqual("{}", log.OldValues);
        StringAssert.Contains(log.NewValues, "\"ClinicName\":\"Smile Clinic\"");
        Assert.IsFalse(log.NewValues!.Contains("\"ClinicID\""), "Generated key must be excluded from the payload.");
        Assert.AreEqual(new DateTime(2026, 12, 11, 8, 30, 0, DateTimeKind.Utc), log.ChangedAt);
    }

    [TestMethod]
    public async Task Update_Records_Only_Changed_Fields()
    {
        var lab = await SeedLabAsync();
        var clinic = await SeedClinicAsync(lab);

        clinic.ClinicName = "Bright Clinic";
        clinic.Phone = "555-0100";
        await _context.SaveChangesAsync();

        var log = await _context.AuditLogs
            .Where(l => l.TableName == "Clinics" && l.Action == AuditAction.UPDATE)
            .SingleAsync();

        StringAssert.Contains(log.OldValues, "\"ClinicName\":\"Smile Clinic\"");
        StringAssert.Contains(log.NewValues, "\"ClinicName\":\"Bright Clinic\"");
        StringAssert.Contains(log.NewValues, "\"Phone\":\"555-0100\"");
        Assert.IsFalse(log.NewValues!.Contains("\"LabID\""), "Unchanged fields must not appear in the update payload.");
        Assert.IsFalse(log.NewValues.Contains("\"TaxNumber\""), "Unchanged fields must not appear in the update payload.");
    }

    [TestMethod]
    public async Task Soft_Delete_Is_Recorded_As_Delete_With_Old_Snapshot()
    {
        var lab = await SeedLabAsync();
        var clinic = await SeedClinicAsync(lab);

        _context.Clinics.Remove(clinic);
        await _context.SaveChangesAsync();

        var persisted = await _context.Clinics
            .IgnoreQueryFilters()
            .SingleAsync(c => c.ClinicID == clinic.ClinicID);
        Assert.IsTrue(persisted.IsDeleted);

        var log = await _context.AuditLogs
            .Where(l => l.TableName == "Clinics" && l.Action == AuditAction.DELETE)
            .SingleAsync();

        Assert.AreEqual("{}", log.NewValues);
        StringAssert.Contains(log.OldValues, "\"ClinicName\":\"Smile Clinic\"");
    }

    [TestMethod]
    public async Task Sensitive_Fields_Are_Redacted()
    {
        var lab = await SeedLabAsync();
        var role = new Role { Name = "Admin" };
        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        var user = new User
        {
            LabID = lab.LabID,
            UserName = "secret-user",
            FullName = "Secret User",
            PasswordHash = "super-secret-hash",
            SecurityStamp = "stamp-value",
            RoleId = role.Id,
            Role = role
        };
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var log = await _context.AuditLogs.SingleAsync(l => l.TableName == "AspNetUsers");

        StringAssert.Contains(log.NewValues, "***REDACTED***");
        Assert.IsFalse(log.NewValues!.Contains("super-secret-hash"), "Password hash leaked into the audit payload.");
        Assert.IsFalse(log.NewValues.Contains("stamp-value"), "Security stamp leaked into the audit payload.");
    }

    [TestMethod]
    public async Task Audit_Log_Table_Is_Never_Audited()
    {
        var lab = await SeedLabAsync();
        var clinic = await SeedClinicAsync(lab);
        clinic.ClinicName = "Renamed";
        await _context.SaveChangesAsync();

        Assert.IsFalse(await _context.AuditLogs.AnyAsync(l => l.TableName == "AuditLogs"));
        Assert.IsTrue(await _context.AuditLogs.AnyAsync());
    }

    [TestMethod]
    public async Task New_Lab_Audit_Uses_Its_Generated_Tenant_Id()
    {
        var lab = await SeedLabAsync();

        var log = await _context.AuditLogs.SingleAsync(l => l.TableName == "Labs");

        Assert.AreEqual(lab.LabID, log.RecordID);
        Assert.AreEqual(lab.LabID, log.LabID);
    }
}
