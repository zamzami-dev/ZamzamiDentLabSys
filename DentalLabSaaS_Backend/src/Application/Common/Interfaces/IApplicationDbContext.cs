using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Common.Interfaces
{
    public interface IApplicationDbContext
    {
        DbSet<Lab> Labs { get; set; }
        DbSet<User> Users { get; set; }
        DbSet<Clinic> Clinics { get; set; }
        DbSet<Dentist> Dentists { get; set; }
        DbSet<Patient> Patients { get; set; }
        DbSet<Product> Products { get; set; }
        DbSet<ProductCategory> ProductCategories { get; set; }
        DbSet<Case> Cases { get; set; }
        DbSet<CaseItem> CaseItems { get; set; }
        DbSet<CaseRequest> CaseRequests { get; set; }
        DbSet<CaseRequestItem> CaseRequestItems { get; set; }
        DbSet<CaseRequestAttachment> CaseRequestAttachments { get; set; }
        DbSet<Technician> Technicians { get; set; }
        DbSet<CaseStep> CaseSteps { get; set; }
        DbSet<WorkStageType> WorkStageTypes { get; set; }
        DbSet<Material> Materials { get; set; }
        DbSet<Supplier> Suppliers { get; set; }
        DbSet<InventoryMovement> InventoryMovements { get; set; }
        DbSet<Purchase> Purchases { get; set; }
        DbSet<Invoice> Invoices { get; set; }
        DbSet<Payment> Payments { get; set; }
        DbSet<Notification> Notifications { get; set; }
        DbSet<ShadeGuide> ShadeGuides { get; set; }
        DbSet<ReworkRequest> ReworkRequests { get; set; }
        DbSet<ReworkRequestStep> ReworkRequestSteps { get; set; }
        DbSet<CaseTrial> CaseTrials { get; set; }
        DbSet<CaseEvent> CaseEvents { get; set; }
        DbSet<WarrantyPolicy> WarrantyPolicies { get; set; }
        DbSet<AuditLog> AuditLogs { get; set; }

        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}