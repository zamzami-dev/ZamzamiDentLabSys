using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Reports.Queries
{
    /// <summary>
    /// Sensitive-operation audit report. Surfaces who changed what, highlights
    /// deletions and price/cost changes, and never returns raw old/new payloads
    /// (only the list of changed field names) to avoid leaking secrets.
    /// </summary>
    public record GetAuditReportQuery(
        int LabID,
        DateTime From,
        DateTime To,
        string? TableName = null,
        string? Action = null,
        int? UserID = null,
        string? Search = null) : IRequest<AuditReportDto>;

    public class GetAuditReportQueryHandler
        : IRequestHandler<GetAuditReportQuery, AuditReportDto>
    {
        private const int MaxScan = 3000;
        private const int MaxRows = 500;

        private static readonly string[] PriceTokens =
        {
            "price", "cost", "amount", "salary", "rate", "wage", "total", "discount"
        };

        private readonly IUnitOfWork _unitOfWork;

        public GetAuditReportQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<AuditReportDto> Handle(
            GetAuditReportQuery request,
            CancellationToken cancellationToken)
        {
            var from = request.From.Date;
            var to = request.To.Date.AddDays(1);

            var query = _unitOfWork.Repository<AuditLog>().Query()
                .Where(l => l.LabID == request.LabID &&
                            l.ChangedAt >= from && l.ChangedAt < to);

            if (!string.IsNullOrWhiteSpace(request.TableName))
                query = query.Where(l => l.TableName == request.TableName);

            if (!string.IsNullOrWhiteSpace(request.Action) &&
                Enum.TryParse<AuditAction>(request.Action, true, out var action))
                query = query.Where(l => l.Action == action);

            if (request.UserID.HasValue)
                query = query.Where(l => l.ChangedByUserID == request.UserID.Value);

            if (!string.IsNullOrWhiteSpace(request.Search))
            {
                var term = request.Search.Trim();
                query = query.Where(l =>
                    (l.OldValues != null && l.OldValues.Contains(term)) ||
                    (l.NewValues != null && l.NewValues.Contains(term)));
            }

            var logs = await query
                .OrderByDescending(l => l.ChangedAt)
                .Take(MaxScan)
                .Select(l => new
                {
                    l.LogID,
                    l.TableName,
                    l.RecordID,
                    l.Action,
                    l.ChangedByUserID,
                    l.ChangedAt,
                    l.OldValues,
                    l.NewValues
                })
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            var userIds = logs
                .Where(l => l.ChangedByUserID.HasValue)
                .Select(l => l.ChangedByUserID!.Value)
                .Distinct()
                .ToList();

            var names = userIds.Count == 0
                ? new Dictionary<int, string>()
                : (await _unitOfWork.Repository<User>().Query()
                    .Where(u => userIds.Contains(u.Id))
                    .Select(u => new { u.Id, Name = u.FullName })
                    .AsNoTracking()
                    .ToListAsync(cancellationToken))
                    .ToDictionary(u => u.Id, u => string.IsNullOrWhiteSpace(u.Name) ? $"#{u.Id}" : u.Name);

            var analysed = logs
                .Select(l =>
                {
                    var fields = ExtractFields(l.OldValues, l.NewValues);
                    var isPrice = fields.Any(IsPriceField);
                    return new AuditRowDto
                    {
                        LogID = l.LogID,
                        TableName = l.TableName,
                        RecordID = l.RecordID,
                        Action = l.Action.ToString(),
                        ChangedByUserID = l.ChangedByUserID,
                        ChangedByUserName = l.ChangedByUserID.HasValue &&
                                            names.TryGetValue(l.ChangedByUserID.Value, out var name)
                            ? name
                            : null,
                        ChangedAt = l.ChangedAt,
                        ChangedFields = fields.Take(12).ToList(),
                        FieldCount = fields.Count,
                        IsPriceChange = isPrice,
                        IsDeletion = l.Action == AuditAction.DELETE
                    };
                })
                .ToList();

            var inserts = analysed.Count(r => r.Action == nameof(AuditAction.INSERT));
            var updates = analysed.Count(r => r.Action == nameof(AuditAction.UPDATE));
            var deletes = analysed.Count(r => r.Action == nameof(AuditAction.DELETE));

            var tables = analysed
                .GroupBy(r => r.TableName)
                .Select(g => new AuditBreakdownDto { Key = g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .ToList();

            var actions = analysed
                .GroupBy(r => r.Action)
                .Select(g => new AuditBreakdownDto { Key = g.Key, Count = g.Count() })
                .OrderByDescending(g => g.Count)
                .ToList();

            var users = analysed
                .GroupBy(r => new { r.ChangedByUserID, r.ChangedByUserName })
                .Select(g => new AuditUserBreakdownDto
                {
                    UserID = g.Key.ChangedByUserID,
                    UserName = g.Key.ChangedByUserName ?? "—",
                    Count = g.Count(),
                    Deletes = g.Count(r => r.IsDeletion)
                })
                .OrderByDescending(g => g.Count)
                .ToList();

            var byDay = (to - from).TotalDays <= 62;
            var trend = analysed
                .GroupBy(r => byDay
                    ? r.ChangedAt.ToString("yyyy-MM-dd")
                    : r.ChangedAt.ToString("yyyy-MM"))
                .OrderBy(g => g.Key)
                .Select(g => new AuditTrendDto
                {
                    Period = g.Key,
                    Inserts = g.Count(r => r.Action == nameof(AuditAction.INSERT)),
                    Updates = g.Count(r => r.Action == nameof(AuditAction.UPDATE)),
                    Deletes = g.Count(r => r.Action == nameof(AuditAction.DELETE))
                })
                .ToList();

            return new AuditReportDto
            {
                From = from,
                To = to.AddDays(-1),
                Kpis = new AuditKpisDto
                {
                    TotalChanges = analysed.Count,
                    Inserts = inserts,
                    Updates = updates,
                    Deletes = deletes,
                    PriceChanges = analysed.Count(r => r.IsPriceChange),
                    DistinctUsers = analysed.Where(r => r.ChangedByUserID.HasValue)
                        .Select(r => r.ChangedByUserID!.Value).Distinct().Count(),
                    DistinctTables = tables.Count
                },
                Tables = tables,
                Actions = actions,
                Users = users,
                Trend = trend,
                Rows = analysed.Take(MaxRows).ToList()
            };
        }

        private static List<string> ExtractFields(string? oldValues, string? newValues)
        {
            var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Collect(oldValues, fields);
            Collect(newValues, fields);
            return fields.OrderBy(f => f).ToList();
        }

        private static void Collect(string? json, HashSet<string> into)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind == JsonValueKind.Object)
                {
                    foreach (var property in document.RootElement.EnumerateObject())
                        into.Add(property.Name);
                }
            }
            catch (JsonException)
            {
                // Audit payloads are free-form; unparseable values simply yield no fields.
            }
        }

        private static bool IsPriceField(string field) =>
            PriceTokens.Any(token => field.Contains(token, StringComparison.OrdinalIgnoreCase));
    }
}
