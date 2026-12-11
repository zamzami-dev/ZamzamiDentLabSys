using Application.Common.Interfaces;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Services;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage;
using System.Reflection;
using System.Text.Json;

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
        public DbSet<ReworkRequestStep> ReworkRequestSteps { get; set; } = null!;
        public DbSet<CaseTrial> CaseTrials { get; set; } = null!;
        public DbSet<CaseEvent> CaseEvents { get; set; } = null!;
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
            // Snapshot change information before EF Core marks properties as saved.
            // Audit rows are written in the same transaction as the business change.
            var auditCandidates = ChangeTracker.Entries()
                .Where(IsAuditableEntry)
                .ToList();

            var originalStates = auditCandidates.ToDictionary(
                entry => entry.Entity,
                entry => entry.State,
                ReferenceEqualityComparer.Instance);

            ApplyAuditableTimestamps();
            ApplySoftDelete();

            var pendingAudit = CaptureAuditEntries(auditCandidates, originalStates);
            if (pendingAudit.Count == 0)
            {
                return await base.SaveChangesAsync(cancellationToken);
            }

            var ownsTransaction = Database.CurrentTransaction == null;
            IDbContextTransaction? transaction = ownsTransaction
                ? await Database.BeginTransactionAsync(cancellationToken)
                : null;

            await using (transaction)
            {
                try
                {
                    var result = await base.SaveChangesAsync(cancellationToken);

                    var auditLogs = pendingAudit.Select(CreateAuditLog).ToList();
                    AuditLogs.AddRange(auditLogs);
                    await base.SaveChangesAsync(cancellationToken);

                    if (ownsTransaction && transaction != null)
                    {
                        await transaction.CommitAsync(cancellationToken);
                    }

                    return result;
                }
                catch (Exception exception)
                {
                    if (ownsTransaction && transaction != null)
                    {
                        try
                        {
                            await transaction.RollbackAsync(CancellationToken.None);
                        }
                        catch (Exception rollbackException)
                        {
                            throw new AggregateException(
                                "The operation failed and rolling back its transaction also failed.",
                                exception,
                                rollbackException);
                        }
                    }

                    throw;
                }
            }
        }

        private void ApplyAuditableTimestamps()
        {
            var now = _dateTimeService.Now;
            foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = now;
                        entry.Entity.UpdatedAt = now;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = now;
                        break;
                }
            }
        }

        private void ApplySoftDelete()
        {
            // Convert hard deletion of a soft-deletable entity into a tombstone.
            foreach (var entry in ChangeTracker.Entries<ISoftDelete>())
            {
                if (entry.State != EntityState.Deleted) continue;

                entry.State = EntityState.Modified;
                entry.Entity.IsDeleted = true;
                entry.Entity.DeletedAt = _dateTimeService.Now;
            }
        }

        private List<PendingAuditEntry> CaptureAuditEntries(
            List<EntityEntry> auditCandidates,
            Dictionary<object, EntityState> originalStates)
        {
            var pending = new List<PendingAuditEntry>();
            var changedByUserID = _currentUserService.UserId;
            var changedAt = _dateTimeService.UtcNow;

            foreach (var entry in auditCandidates)
            {
                var originalState = originalStates[entry.Entity];
                var isInsert = originalState == EntityState.Added;
                var isModified = originalState == EntityState.Modified;
                var isDelete = originalState == EntityState.Deleted || IsSoftDeleteTransition(entry, originalState);

                if (!isInsert && !isModified && !isDelete) continue;

                var changedProperties = entry.Properties
                    .Where(property => property.IsModified)
                    .OrderBy(property => property.Metadata.Name)
                    .ToList();

                // Some callers explicitly mark an entity modified even when no
                // persisted property differs. Avoid empty UPDATE audit noise.
                if (isModified && !isDelete && changedProperties.Count == 0) continue;

                AuditAction action;
                if (isInsert)
                {
                    action = AuditAction.INSERT;
                }
                else if (isDelete)
                {
                    action = AuditAction.DELETE;
                }
                else
                {
                    action = AuditAction.UPDATE;
                }

                string oldValues;
                string newValues;

                if (isInsert)
                {
                    var primaryKeyNames = GetPrimaryKeyNames(entry);
                    oldValues = EmptyJsonObject;
                    newValues = Snapshot(
                        entry,
                        entry.Properties,
                        originalValue: false,
                        excludedPropertyNames: primaryKeyNames);
                }
                else if (isDelete)
                {
                    oldValues = Snapshot(
                        entry,
                        entry.Properties,
                        originalValue: true,
                        excludedPropertyNames: null);
                    newValues = EmptyJsonObject;
                }
                else
                {
                    oldValues = Snapshot(entry, changedProperties, originalValue: true, excludedPropertyNames: null);
                    newValues = Snapshot(entry, changedProperties, originalValue: false, excludedPropertyNames: null);
                }

                pending.Add(new PendingAuditEntry
                {
                    Entry = entry,
                    TableName = entry.Metadata.GetTableName() ?? entry.Entity.GetType().Name,
                    LabID = ResolveLabID(entry),
                    RecordID = ExtractRecordID(entry),
                    Action = action,
                    ChangedByUserID = changedByUserID,
                    ChangedAt = changedAt,
                    OldValues = oldValues,
                    NewValues = newValues
                });
            }

            return pending;
        }

        private AuditLog CreateAuditLog(PendingAuditEntry pending)
        {
            // Tenant keys are resolved again for inserts: a newly added Lab has
            // no key until base.SaveChangesAsync has run, so capturing the
            // tenant id earlier would fall back to the acting user's lab.
            var labID = pending.Action == AuditAction.INSERT
                ? ResolveLabID(pending.Entry)
                : pending.LabID;

            if (labID == 0)
            {
                labID = ResolveLabID(pending.Entry);
            }

            if (labID == 0 && _currentUserService.LabId.HasValue)
            {
                labID = _currentUserService.LabId.Value;
            }

            // EF Core uses temporary negative keys for Added entities until
            // base.SaveChangesAsync completes. Read inserted keys only afterward.
            var recordID = pending.Action == AuditAction.INSERT
                ? ExtractRecordID(pending.Entry)
                : pending.RecordID != 0
                    ? pending.RecordID
                    : ExtractRecordID(pending.Entry);

            return new AuditLog
            {
                LabID = labID,
                TableName = pending.TableName,
                RecordID = recordID,
                Action = pending.Action,
                ChangedByUserID = pending.ChangedByUserID,
                ChangedAt = pending.ChangedAt,
                OldValues = pending.OldValues,
                NewValues = pending.NewValues
            };
        }

        private static bool IsAuditableEntry(EntityEntry entry)
        {
            if (entry.Entity.GetType() == typeof(AuditLog)) return false;

            var state = entry.State;
            if (state != EntityState.Added &&
                state != EntityState.Modified &&
                state != EntityState.Deleted)
            {
                return false;
            }

            var entityType = entry.Entity.GetType();
            return typeof(AuditableEntity).IsAssignableFrom(entityType) ||
                   entityType == typeof(User) ||
                   entityType == typeof(Role);
        }

        private static bool IsSoftDeleteTransition(EntityEntry entry, EntityState originalState)
        {
            if (originalState == EntityState.Deleted) return true;
            if (originalState != EntityState.Modified || entry.Entity is not ISoftDelete) return false;

            var isDeletedProperty = FindProperty(entry, "IsDeleted");
            if (isDeletedProperty == null) return false;

            var wasDeleted = isDeletedProperty.OriginalValue is bool original && original;
            var isDeleted = isDeletedProperty.CurrentValue is bool current && current;
            return !wasDeleted && isDeleted;
        }

        private static PropertyEntry? FindProperty(EntityEntry entry, string propertyName)
        {
            return entry.Properties.FirstOrDefault(property =>
                string.Equals(property.Metadata.Name, propertyName, StringComparison.OrdinalIgnoreCase));
        }

        private static HashSet<string> GetPrimaryKeyNames(EntityEntry entry)
        {
            var primaryKey = entry.Metadata.FindPrimaryKey();
            if (primaryKey == null) return new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            return primaryKey.Properties
                .Select(property => property.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private int ResolveLabID(EntityEntry entry)
        {
            var labIDProperty = FindProperty(entry, "LabID") ?? FindProperty(entry, "LabId");
            if (labIDProperty?.CurrentValue is int current && current > 0) return current;

            // Lab itself stores the tenant id in its primary key.
            if (entry.Entity is Lab lab && lab.LabID > 0) return lab.LabID;

            return _currentUserService.LabId.GetValueOrDefault();
        }

        private static int ExtractRecordID(EntityEntry entry)
        {
            var primaryKey = entry.Metadata.FindPrimaryKey();
            if (primaryKey == null || primaryKey.Properties.Count != 1) return 0;

            var property = FindProperty(entry, primaryKey.Properties[0].Name);
            var value = property?.CurrentValue;

            return value switch
            {
                int intValue => intValue,
                short shortValue => shortValue,
                byte byteValue => byteValue,
                long longValue when longValue >= int.MinValue && longValue <= int.MaxValue => (int)longValue,
                _ => int.TryParse(value?.ToString(), out var parsed) ? parsed : 0
            };
        }

        private const string EmptyJsonObject = "{}";
        private const string RedactedValue = "***REDACTED***";

        private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "Password",
            "PasswordHash",
            "PasswordSalt",
            "CurrentPassword",
            "NewPassword",
            "SecurityStamp",
            "TwoFactorRecoveryCodes",
            "Token",
            "TokenHash",
            "RefreshToken",
            "RefreshTokenHash",
            "ReplacedByTokenHash",
            "AccessToken",
            "Secret",
            "SecretKey",
            "PrivateKey",
            "ApiKey"
        };

        private static string Snapshot(
            EntityEntry entry,
            IEnumerable<PropertyEntry> properties,
            bool originalValue,
            HashSet<string>? excludedPropertyNames)
        {
            var values = new SortedDictionary<string, object?>(StringComparer.OrdinalIgnoreCase);

            foreach (var property in properties)
            {
                var propertyName = property.Metadata.Name;
                if (excludedPropertyNames?.Contains(propertyName) == true) continue;

                // Secrets are never written to the audit payload. A redacted
                // placeholder still shows that a secret field was supplied/changed.
                object? value = SensitivePropertyNames.Contains(propertyName)
                    ? RedactedValue
                    : NormalizeValue(originalValue ? GetOriginalValue(property) : property.CurrentValue);

                values[propertyName] = value;
            }

            return JsonSerializer.Serialize(values);
        }

        private static object? GetOriginalValue(PropertyEntry property)
        {
            try
            {
                return property.OriginalValue;
            }
            catch (InvalidOperationException)
            {
                return null;
            }
        }

        private static object? NormalizeValue(object? value)
        {
            if (value == null) return null;
            if (value is byte[]) return "***BINARY***";
            if (value is Enum enumValue) return enumValue.ToString();
            if (value is DateTime dateTime) return dateTime;
            if (value is DateTimeOffset dateTimeOffset) return dateTimeOffset;
            if (value is string stringValue) return stringValue;

            // System.Text.Json does not serialize every provider-specific CLR
            // type. Scalar EF properties in this application are covered above;
            // stringify anything unusual rather than failing a business update.
            if (value is decimal || value is bool || value is int || value is long ||
                value is short || value is byte || value is float || value is double ||
                value is Guid || value is char || value is uint || value is ulong ||
                value is ushort || value is sbyte)
            {
                return value;
            }

            return value.ToString();
        }

        private sealed class PendingAuditEntry
        {
            public EntityEntry Entry { get; init; } = null!;
            public string TableName { get; init; } = string.Empty;
            public int LabID { get; init; }
            public int RecordID { get; init; }
            public AuditAction Action { get; init; }
            public int? ChangedByUserID { get; init; }
            public DateTime ChangedAt { get; init; }
            public string OldValues { get; init; } = EmptyJsonObject;
            public string NewValues { get; init; } = EmptyJsonObject;
        }
    }
}