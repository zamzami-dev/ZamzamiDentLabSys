using Application.Common.Interfaces;
using Domain.Enums;
using Domain.Interfaces.Services;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace API.Services
{
    /// <summary>
    /// يفحص دورياً الحالات والفاتورة المتأخرة وينتج إشعارات مع مفتاح منع تكرار
    /// يومي، حتى لا يتكرر نفس التنبيه مع كل دورة.
    /// </summary>
    public class NotificationScanWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<NotificationScanWorker> _logger;

        public NotificationScanWorker(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<NotificationScanWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (bool.TryParse(_configuration["Notifications:Enabled"], out var enabled) && !enabled)
            {
                _logger.LogInformation("Automatic notification scanning is disabled.");
                return;
            }

            var intervalMinutes = int.TryParse(_configuration["Notifications:ScanIntervalMinutes"], out var minutes) && minutes > 0
                ? minutes
                : 360;

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ScanAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Notification scan failed.");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromMinutes(intervalMinutes), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async Task ScanAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();

            var today = DateTime.Today;
            var dayKey = today.ToString("yyyyMMdd");

            var overdueCases = await db.Cases.AsNoTracking()
                .Where(c => !c.IsDeleted &&
                            c.Status != CaseStatus.Delivered &&
                            c.Status != CaseStatus.Cancelled &&
                            c.DueDate < today.AddDays(1))
                .Select(c => new { c.CaseID, c.LabID, c.CaseNumber, c.DueDate })
                .ToListAsync(cancellationToken);

            foreach (var item in overdueCases)
            {
                await notifications.DispatchAsync(new NotificationDispatch
                {
                    LabID = item.LabID,
                    Type = NotificationType.CaseDue,
                    Title = "حالة مستحقة",
                    Body = $"الحالة {item.CaseNumber} تجاوزت تاريخ الاستحقاق ({item.DueDate:yyyy-MM-dd}).",
                    RelatedEntity = "Case",
                    RelatedID = item.CaseID,
                    TemplateKey = "caseDue",
                    TemplateData = JsonSerializer.Serialize(new
                    {
                        caseNumber = item.CaseNumber,
                        dueDate = item.DueDate.ToString("yyyy-MM-dd")
                    }),
                    DedupeKey = $"case-due:{item.CaseID}:{dayKey}"
                });
            }

            var overdueInvoices = await db.Invoices.AsNoTracking()
                .Where(i => !i.IsDeleted &&
                            i.Status != InvoiceStatus.Paid &&
                            i.Status != InvoiceStatus.Cancelled &&
                            i.DueDate < today &&
                            i.SubTotal - i.DiscountAmount + i.TaxAmount > i.AmountPaid)
                .Select(i => new
                {
                    i.InvoiceID,
                    i.LabID,
                    i.InvoiceNumber,
                    i.DueDate,
                    Balance = i.SubTotal - i.DiscountAmount + i.TaxAmount - i.AmountPaid
                })
                .ToListAsync(cancellationToken);

            foreach (var invoice in overdueInvoices)
            {
                await notifications.DispatchAsync(new NotificationDispatch
                {
                    LabID = invoice.LabID,
                    Type = NotificationType.InvoiceOverdue,
                    Title = "فاتورة متأخرة",
                    Body = $"الفاتورة {invoice.InvoiceNumber} متأخرة بمبلغ {invoice.Balance:0.00}.",
                    RelatedEntity = "Invoice",
                    RelatedID = invoice.InvoiceID,
                    TemplateKey = "invoiceOverdue",
                    TemplateData = JsonSerializer.Serialize(new
                    {
                        invoiceNumber = invoice.InvoiceNumber,
                        balance = invoice.Balance,
                        dueDate = invoice.DueDate.ToString("yyyy-MM-dd")
                    }),
                    DedupeKey = $"invoice-overdue:{invoice.InvoiceID}:{dayKey}"
                });
            }

            if (overdueCases.Count > 0 || overdueInvoices.Count > 0)
            {
                _logger.LogInformation(
                    "Notification scan produced {CaseCount} case reminders and {InvoiceCount} invoice reminders.",
                    overdueCases.Count, overdueInvoices.Count);
            }
        }
    }
}
