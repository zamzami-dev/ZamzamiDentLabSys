using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Services;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Application.Features.CaseRequests
{
    public static class CaseRequestMapping
    {
        public const string AttachmentFolder = "case-requests";

        public static string PatientName(CaseRequest request) =>
            request.Patient != null
                ? $"{request.Patient.FirstName} {request.Patient.LastName}".Trim()
                : request.PatientNameFree;

        public static string DentistName(CaseRequest request) =>
            request.Dentist != null
                ? $"{request.Dentist.FirstName} {request.Dentist.LastName}".Trim()
                : string.Empty;

        public static string UserName(User? user) =>
            user == null ? string.Empty : (string.IsNullOrWhiteSpace(user.FullName) ? user.UserName ?? string.Empty : user.FullName);

        public static string AttachmentUrl(string storedFileName) =>
            $"/uploads/{AttachmentFolder}/{storedFileName}";

        public static CaseRequestListDto ToListDto(CaseRequest request) => new()
        {
            CaseRequestID = request.CaseRequestID,
            RequestNumber = request.RequestNumber,
            ClinicName = request.Clinic?.ClinicName ?? string.Empty,
            DentistName = DentistName(request),
            PatientName = PatientName(request),
            ProductName = request.Items
                .OrderBy(i => i.SortOrder)
                .Select(i => i.Product?.ProductName)
                .FirstOrDefault(),
            Status = request.Status.ToString(),
            Priority = request.Priority.ToString(),
            DueDate = request.DueDate,
            SubmittedAt = request.SubmittedAt,
            ItemCount = request.Items.Count,
            AttachmentCount = request.Attachments.Count,
            RejectionReason = request.RejectionReason,
            CaseID = request.CaseID,
            CaseNumber = request.Case?.CaseNumber
        };

        public static CaseRequestDto ToDto(CaseRequest request) => new()
        {
            CaseRequestID = request.CaseRequestID,
            RequestNumber = request.RequestNumber,
            ClinicID = request.ClinicID,
            ClinicName = request.Clinic?.ClinicName ?? string.Empty,
            DentistID = request.DentistID,
            DentistName = DentistName(request),
            PatientID = request.PatientID,
            PatientName = PatientName(request),
            RequestedByName = UserName(request.RequestedByUser),
            SubmittedAt = request.SubmittedAt,
            DueDate = request.DueDate,
            Priority = request.Priority.ToString(),
            ImpressionType = request.ImpressionType,
            ClinicalNotes = request.ClinicalNotes,
            SpecialInstructions = request.SpecialInstructions,
            Status = request.Status.ToString(),
            RejectionReason = request.RejectionReason,
            ReviewedByName = request.ReviewedByUser == null ? null : UserName(request.ReviewedByUser),
            ReviewedAt = request.ReviewedAt,
            CaseID = request.CaseID,
            CaseNumber = request.Case?.CaseNumber,
            Items = request.Items
                .OrderBy(i => i.SortOrder)
                .Select(i => new CaseRequestItemDto
                {
                    CaseRequestItemID = i.CaseRequestItemID,
                    ProductID = i.ProductID,
                    ProductName = i.Product?.ProductName ?? string.Empty,
                    ToothNumbers = i.ToothNumbers,
                    ShadeID = i.ShadeID,
                    ShadeCode = i.Shade?.ShadeCode,
                    ShadeNote = i.ShadeNote,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineTotal = (i.UnitPrice ?? i.Product?.BasePrice ?? 0) * i.Quantity,
                    Notes = i.Notes
                })
                .ToList(),
            Attachments = request.Attachments
                .OrderByDescending(a => a.CreatedAt)
                .Select(a => new CaseRequestAttachmentDto
                {
                    AttachmentID = a.AttachmentID,
                    FileName = a.FileName,
                    ContentType = a.ContentType,
                    FileSize = a.FileSize,
                    Url = AttachmentUrl(a.StoredFileName),
                    CreatedAt = a.CreatedAt
                })
                .ToList()
        };
    }

    internal static class CaseRequestAccess
    {
        public static bool IsDentistPortalUser(ICurrentUserService user) =>
            Application.Common.Security.PortalScope.IsDentistPortal(user);

        public static bool IsClinicPortalUser(ICurrentUserService user) =>
            Application.Common.Security.PortalScope.IsClinicPortal(user);

        public static bool CanAccess(ICurrentUserService user, CaseRequest request)
        {
            if (IsDentistPortalUser(user))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(user);
                return dentistId.HasValue && dentistId.Value == request.DentistID;
            }

            if (IsClinicPortalUser(user))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(user);
                return clinicId.HasValue && clinicId.Value == request.ClinicID;
            }

            return true;
        }

        public static IEnumerable<CaseRequest> ApplyScope(IEnumerable<CaseRequest> requests, ICurrentUserService user)
        {
            if (IsDentistPortalUser(user))
            {
                var dentistId = Application.Common.Security.PortalScope.DentistId(user);
                return dentistId.HasValue
                    ? requests.Where(r => r.DentistID == dentistId.Value)
                    : Enumerable.Empty<CaseRequest>();
            }

            if (IsClinicPortalUser(user))
            {
                var clinicId = Application.Common.Security.PortalScope.ClinicId(user);
                return clinicId.HasValue
                    ? requests.Where(r => r.ClinicID == clinicId.Value)
                    : Enumerable.Empty<CaseRequest>();
            }

            return requests;
        }

        public static void EnsureCanAccess(ICurrentUserService user, CaseRequest request)
        {
            if (!CanAccess(user, request))
                throw new ForbiddenAccessException();
        }
    }
}
