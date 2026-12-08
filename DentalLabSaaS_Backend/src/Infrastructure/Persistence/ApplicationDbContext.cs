using Application.Common.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace Infrastructure.Persistence
{
    public class ApplicationDbContext : IdentityDbContext<User,Role,int>, IApplicationDbContext
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly IDateTimeService _dateTimeService;

        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, 
            ICurrentUserService currentUserService, 
            IDateTimeService dateTimeService) : base(options)
        {
            _currentUserService = currentUserService;
            _dateTimeService = dateTimeService;
        }

        public DbSet<Lab> Labs { get; set; } = null!;
        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        public DbSet<Clinic> Clinics { get; set; } = null!;
        public DbSet<Dentist> Dentists { get; set; } = null!;
        public DbSet<Patient> Patients { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<ProductCategory> ProductCategories { get; set; } = null!;
        public DbSet<MeasurementUnit> Units { get; set; } = null!;
        public DbSet<Case> Cases { get; set; } = null!;
        public DbSet<CaseItem> CaseItems { get; set; } = null!;
        public DbSet<CaseRequest> CaseRequests { get; set; } = null!;
        public DbSet<CaseRequestItem> CaseRequestItems { get; set; } = null!;
        public DbSet<CaseRequestAttachment> CaseRequestAttachments { get; set; } = null!;
        public DbSet<Technician> Technicians { get; set; } = null!;
        public DbSet<CaseStep> CaseSteps { get; set; } = null!;
        public DbSet<WorkStageType> WorkStageTypes { get; set; } = null!;
        public DbSet<Material> Materials { get; set; } = null!;
        public DbSet<Supplier> Suppliers { get; set; } = null!;
        public DbSet<InventoryMovement> InventoryMovements { get; set; } = null!;
        public DbSet<Purchase> Purchases { get; set; } = null!;
        public DbSet<PurchaseItem> PurchaseItems { get; set; } = null!;
        public DbSet<Invoice> Invoices { get; set; } = null!;
        public DbSet<InvoiceLine> InvoiceLines { get; set; } = null!;
public DbSet<Payment> Payments { get; set; } = null!;
        public DbSet<CashAccount> CashAccounts { get; set; } = null!;
        public DbSet<CashTransaction> CashTransactions { get; set; } = null!;
        public DbSet<DocumentSequence> DocumentSequences { get; set; } = null!;
        public DbSet<ExpenseCategory> ExpenseCategories { get; set; } = null!;
        public DbSet<Expense> Expenses { get; set; } = null!;
        public DbSet<SalaryPayment> SalaryPayments { get; set; } = null!;
        public DbSet<Custody> Custodies { get; set; } = null!;
        public DbSet<CustodySettlement> CustodySettlements { get; set; } = null!;
        public DbSet<PurchasePayment> PurchasePayments { get; set; } = null!;
        public DbSet<Notification> Notifications { get; set; } = null!;
        public DbSet<ShadeGuide> ShadeGuides { get; set; } = null!;
        public DbSet<ReworkRequest> ReworkRequests { get; set; } = null!;
        public DbSet<WarrantyPolicy> WarrantyPolicies { get; set; } = null!;
        public DbSet<ProductMaterial> ProductMaterials { get; set; } = null!;
        public DbSet<ProductStage> ProductStages { get; set; } = null!;
        public DbSet<StockAlert> StockAlerts { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<CaseType> CaseTypes { get; set; } = null!;
        public DbSet<TechnicianPricingPolicy> TechnicianPricingPolicies { get; set; } = null!;
        public DbSet<CaseStageLog> CaseStageLogs { get; set; } = null!;
        public DbSet<NotificationPreference> NotificationPreferences { get; set; } = null!;
        public DbSet<NotificationRule> NotificationRules { get; set; } = null!;
        public DbSet<NotificationRuleTarget> NotificationRuleTargets { get; set; } = null!;
        public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
            base.OnModelCreating(modelBuilder);
            //decimal property
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(decimal) ||
                        property.ClrType == typeof(decimal?))
                    {
                        property.SetPrecision(18);
                        property.SetScale(2);
                    }
                }
            }
            modelBuilder.Entity<Case>()
                .HasMany(c => c.ReworkRequests)
                .WithOne(r => r.NewCase)
                .HasForeignKey(r => r.NewCaseID) 
                .OnDelete(DeleteBehavior.Cascade);
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = _dateTimeService.Now;
                        entry.Entity.UpdatedAt = _dateTimeService.Now;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = _dateTimeService.Now;
                        break;
                }
            }

            // Soft delete handling
            foreach (var entry in ChangeTracker.Entries<ISoftDelete>())
            {
                if (entry.State == EntityState.Deleted)
                {
                    entry.State = EntityState.Modified;
                    entry.Entity.IsDeleted = true;
                    entry.Entity.DeletedAt = _dateTimeService.Now;
                }
            }

            var auditEntries = CollectAuditLogs();
            var result = await base.SaveChangesAsync(cancellationToken);

            // Identity columns are only assigned after the first save, so record ids are
            // fixed up here before the audit rows are written.
            if (auditEntries.Count > 0)
            {
                foreach (var (log, entry) in auditEntries)
                {
                    var primaryKey = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey());
                    log.RecordID = primaryKey?.CurrentValue switch
                    {
                        int asInt => asInt,
                        long asLong => (int)asLong,
                        _ => 0
                    };
                }

                AuditLogs.AddRange(auditEntries.Select(a => a.Log));
                await base.SaveChangesAsync(cancellationToken);
            }

            return result;
        }

        private static readonly HashSet<string> SensitiveProperties = new(StringComparer.OrdinalIgnoreCase)
        {
            "PasswordHash", "SecurityStamp", "ConcurrencyStamp", "NormalizedEmail", "NormalizedUserName"
        };

        /// <summary>
        /// Builds audit entries for lab-scoped entities changed by an authenticated user.
        /// Seed and background writes (no current user) are not audited to keep the trail
        /// focused on human actions.
        /// </summary>
        private List<(AuditLog Log, Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry Entry)> CollectAuditLogs()
        {
            var userId = _currentUserService.UserId;
            if (!userId.HasValue)
                return new List<(AuditLog, Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry)>();

            var now = _dateTimeService.Now;
            var logs = new List<(AuditLog Log, Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry Entry)>();

            foreach (var entry in ChangeTracker.Entries())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
                    continue;

                if (entry.Entity is AuditLog) continue;

                // Only audit entities that belong to a lab.
                var labProperty = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "LabID");
                if (labProperty == null) continue;

                var isDeleted = entry.State == EntityState.Deleted;
                if (!isDeleted && entry.Entity is ISoftDelete soft && soft.IsDeleted &&
                    entry.Property(nameof(ISoftDelete.IsDeleted)).IsModified)
                    isDeleted = true;

                var action = entry.State == EntityState.Added
                    ? AuditAction.INSERT
                    : isDeleted
                        ? AuditAction.DELETE
                        : AuditAction.UPDATE;

                var labId = labProperty.CurrentValue is int lab ? lab : 0;

                string? oldValues = null;
                string? newValues = null;

                if (entry.State == EntityState.Added)
                {
                    newValues = SerializeValues(entry.Properties
                        .Where(p => !p.Metadata.IsPrimaryKey() && !SensitiveProperties.Contains(p.Metadata.Name))
                        .Select(p => (p.Metadata.Name, p.CurrentValue)));
                }
                else if (entry.State == EntityState.Deleted)
                {
                    oldValues = SerializeValues(entry.Properties
                        .Where(p => !p.Metadata.IsPrimaryKey() && !SensitiveProperties.Contains(p.Metadata.Name))
                        .Select(p => (p.Metadata.Name, p.OriginalValue)));
                }
                else
                {
                    var changed = entry.Properties
                        .Where(p => p.IsModified && !SensitiveProperties.Contains(p.Metadata.Name))
                        .ToList();
                    if (changed.Count == 0) continue;

                    oldValues = SerializeValues(changed.Select(p => (p.Metadata.Name, p.OriginalValue)));
                    newValues = SerializeValues(changed.Select(p => (p.Metadata.Name, p.CurrentValue)));
                }

                logs.Add((new AuditLog
                {
                    LabID = labId,
                    TableName = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name,
                    // Fixed up after SaveChanges so identity values are real.
                    RecordID = 0,
                    Action = action,
                    ChangedByUserID = userId,
                    ChangedAt = now,
                    OldValues = oldValues,
                    NewValues = newValues
                }, entry));
            }

            return logs;
        }

        private static string? SerializeValues(IEnumerable<(string Name, object? Value)> values)
        {
            var payload = values
                .Take(40)
                .ToDictionary(v => v.Name, v => v.Value?.ToString());

            return payload.Count == 0
                ? null
                : System.Text.Json.JsonSerializer.Serialize(payload);
        }
    }
}