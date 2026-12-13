using Application.Common.Exceptions;
using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using FluentValidation.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.CaseRequests
{
    public record CreateCaseRequestCommand(CreateCaseRequestCommandData Data) : IRequest<int>;

    public class CreateCaseRequestCommandHandler : IRequestHandler<CreateCaseRequestCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;
        private readonly INotificationService _notification;

        public CreateCaseRequestCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime,
            INotificationService notification)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
            _notification = notification;
        }

        public async Task<int> Handle(CreateCaseRequestCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            var (clinicId, dentistId) = await ResolveClinicAndDentistAsync(labId, data.ClinicID, data.DentistID);
            await ValidatePatientAsync(_unitOfWork, labId, data.PatientID, data.PatientNameFree);

            if (data.Items == null || data.Items.Count == 0)
                throw Validation("Items", "At least one request item is required.");

            var now = _dateTime.Now;
            var year = now.Year;
            var sequence = await _unitOfWork.CaseRequests.GetNextRequestSequenceAsync(labId, year);

            var entity = new CaseRequest
            {
                LabID = labId,
                RequestNumber = $"REQ-{labId:D3}-{year}-{sequence:D5}",
                ClinicID = clinicId,
                DentistID = dentistId,
                PatientID = data.PatientID,
                PatientNameFree = string.IsNullOrWhiteSpace(data.PatientNameFree) ? null : data.PatientNameFree.Trim(),
                RequestedByUserID = userId,
                SubmittedAt = now,
                DueDate = data.DueDate,
                Priority = data.Priority,
                ImpressionType = TrimOrNull(data.ImpressionType),
                ClinicalNotes = TrimOrNull(data.ClinicalNotes),
                SpecialInstructions = TrimOrNull(data.SpecialInstructions),
                Status = CaseRequestStatus.Submitted
            };

            byte sortOrder = 1;
            foreach (var item in data.Items)
            {
                entity.Items.Add(await BuildItemAsync(_unitOfWork, labId, item, sortOrder++));
            }

            await _unitOfWork.CaseRequests.AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();

            // A request uploaded from a clinic or dentist portal is intake work for
            // the administration, so notify the users who review requests.
            if (PortalScope.IsClinicPortal(_currentUser) || PortalScope.IsDentistPortal(_currentUser))
                await NotifyAdministrationAsync(entity);

            return entity.CaseRequestID;
        }

        private async Task NotifyAdministrationAsync(CaseRequest request)
        {
            var clinic = await _unitOfWork.Repository<Clinic>().GetByIdAsync(request.ClinicID);
            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(request.DentistID);

            var clinicName = clinic?.ClinicName ?? string.Empty;
            var dentistName = dentist == null
                ? string.Empty
                : $"{dentist.FirstName} {dentist.LastName}".Trim();

            var patientName = request.PatientNameFree;
            if (string.IsNullOrWhiteSpace(patientName) && request.PatientID.HasValue)
            {
                var patient = await _unitOfWork.Repository<Patient>().GetByIdAsync(request.PatientID.Value);
                if (patient != null)
                    patientName = $"{patient.FirstName} {patient.LastName}".Trim();
            }

            var origin = string.IsNullOrWhiteSpace(clinicName) ? string.Empty : $" من {clinicName}";

            await _notification.SendNotificationAsync(
                request.LabID,
                null,
                NotificationType.NewCaseRequest,
                "طلب حالة جديد",
                $"تم استلام طلب جديد {request.RequestNumber}{origin}.",
                "CaseRequest",
                request.CaseRequestID,
                templateKey: "newCaseRequest",
                templateData: System.Text.Json.JsonSerializer.Serialize(new
                {
                    requestNumber = request.RequestNumber,
                    clinicName,
                    dentistName,
                    patientName = patientName ?? string.Empty,
                    priority = request.Priority.ToString()
                }));
        }

        internal static async Task ValidatePatientAsync(IUnitOfWork unitOfWork, int labId, int? patientId, string? patientNameFree)
        {
            if (patientId.HasValue)
            {
                var patient = await unitOfWork.Repository<Patient>().GetByIdAsync(patientId.Value);
                if (patient == null || patient.LabID != labId)
                    throw Validation("PatientID", "The selected patient was not found in this lab.");
                return;
            }

            if (string.IsNullOrWhiteSpace(patientNameFree))
                throw Validation("PatientNameFree", "Patient name is required when no registered patient is selected.");
        }

        internal static async Task<CaseRequestItem> BuildItemAsync(
            IUnitOfWork unitOfWork,
            int labId,
            CreateCaseRequestItemData item,
            byte sortOrder)
        {
            if (item.ProductID <= 0)
                throw Validation("ProductID", "A product is required for every request item.");
            if (string.IsNullOrWhiteSpace(item.ToothNumbers))
                throw Validation("ToothNumbers", "Tooth numbers are required for every request item.");
            if (item.Quantity == 0)
                throw Validation("Quantity", "Quantity must be greater than zero.");
            if (item.UnitPrice.HasValue && item.UnitPrice.Value < 0)
                throw Validation("UnitPrice", "Unit price cannot be negative.");

            var product = await unitOfWork.Repository<Product>().GetByIdAsync(item.ProductID);
            if (product == null || product.IsDeleted || product.LabID != labId)
                throw Validation("ProductID", "The selected product was not found in this lab.");

            if (item.ShadeID.HasValue)
            {
                var shade = await unitOfWork.Repository<ShadeGuide>().GetByIdAsync(item.ShadeID.Value);
                if (shade == null)
                    throw Validation("ShadeID", "The selected shade was not found.");
            }

            return new CaseRequestItem
            {
                ProductID = item.ProductID,
                ToothNumbers = item.ToothNumbers.Trim(),
                ShadeID = item.ShadeID,
                ShadeNote = TrimOrNull(item.ShadeNote),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Notes = TrimOrNull(item.Notes),
                SortOrder = sortOrder
            };
        }

        private async Task<(int ClinicID, int DentistID)> ResolveClinicAndDentistAsync(
            int labId,
            int? clinicId,
            int? dentistId)
        {
            var resolvedDentistId = CaseRequestAccess.IsDentistPortalUser(_currentUser)
                ? _currentUser.LinkedEntityId ?? throw new ForbiddenAccessException()
                : dentistId ?? throw Validation("DentistID", "Dentist is required.");

            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(resolvedDentistId);
            if (dentist == null || dentist.IsDeleted || dentist.LabID != labId)
                throw Validation("DentistID", "The selected dentist was not found in this lab.");

            int resolvedClinicId;
            if (CaseRequestAccess.IsClinicPortalUser(_currentUser))
            {
                resolvedClinicId = _currentUser.LinkedEntityId ?? throw new ForbiddenAccessException();
                if (dentist.ClinicID.HasValue && dentist.ClinicID.Value != resolvedClinicId)
                    throw Validation("DentistID", "The selected dentist does not belong to your clinic.");
            }
            else
            {
                resolvedClinicId = clinicId ?? dentist.ClinicID
                    ?? throw Validation("ClinicID", "Clinic is required.");
            }

            if (clinicId.HasValue && dentist.ClinicID.HasValue && clinicId.Value != dentist.ClinicID.Value)
                throw Validation("ClinicID", "The selected dentist does not belong to the selected clinic.");

            var clinic = await _unitOfWork.Repository<Clinic>().GetByIdAsync(resolvedClinicId);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw Validation("ClinicID", "The selected clinic was not found in this lab.");

            return (resolvedClinicId, resolvedDentistId);
        }

        internal static string? TrimOrNull(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        internal static ValidationException Validation(string property, string message) =>
            new(new[] { new ValidationFailure(property, message) });
    }

    public record UpdateCaseRequestCommand(int CaseRequestID, CreateCaseRequestCommandData Data) : IRequest<bool>;

    public class UpdateCaseRequestCommandHandler : IRequestHandler<UpdateCaseRequestCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateCaseRequestCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateCaseRequestCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            CaseRequestAccess.EnsureCanAccess(_currentUser, entity);

            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Only submitted requests can be edited.");

            var isOwner = entity.RequestedByUserID == _currentUser.UserId;
            if (!isOwner && !await _currentUser.HasPermissionAsync("requests.update"))
                throw new ForbiddenAccessException();

            var data = request.Data;
            var (clinicId, dentistId) = await ResolveClinicAndDentistAsync(labId, data.ClinicID, data.DentistID);
            await CreateCaseRequestCommandHandler.ValidatePatientAsync(_unitOfWork, labId, data.PatientID, data.PatientNameFree);

            if (data.Items == null || data.Items.Count == 0)
                throw CreateCaseRequestCommandHandler.Validation("Items", "At least one request item is required.");

            entity.ClinicID = clinicId;
            entity.DentistID = dentistId;
            entity.PatientID = data.PatientID;
            entity.PatientNameFree = string.IsNullOrWhiteSpace(data.PatientNameFree) ? null : data.PatientNameFree.Trim();
            entity.DueDate = data.DueDate;
            entity.Priority = data.Priority;
            entity.ImpressionType = CreateCaseRequestCommandHandler.TrimOrNull(data.ImpressionType);
            entity.ClinicalNotes = CreateCaseRequestCommandHandler.TrimOrNull(data.ClinicalNotes);
            entity.SpecialInstructions = CreateCaseRequestCommandHandler.TrimOrNull(data.SpecialInstructions);

            foreach (var oldItem in entity.Items.ToList())
                await _unitOfWork.Repository<CaseRequestItem>().DeleteAsync(oldItem);
            entity.Items.Clear();

            byte sortOrder = 1;
            foreach (var item in data.Items)
                entity.Items.Add(await CreateCaseRequestCommandHandler.BuildItemAsync(_unitOfWork, labId, item, sortOrder++));

            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        private async Task<(int ClinicID, int DentistID)> ResolveClinicAndDentistAsync(
            int labId,
            int? clinicId,
            int? dentistId)
        {
            var resolvedDentistId = CaseRequestAccess.IsDentistPortalUser(_currentUser)
                ? _currentUser.LinkedEntityId ?? throw new ForbiddenAccessException()
                : dentistId ?? throw CreateCaseRequestCommandHandler.Validation("DentistID", "Dentist is required.");

            var dentist = await _unitOfWork.Repository<Dentist>().GetByIdAsync(resolvedDentistId);
            if (dentist == null || dentist.IsDeleted || dentist.LabID != labId)
                throw CreateCaseRequestCommandHandler.Validation("DentistID", "The selected dentist was not found in this lab.");

            int resolvedClinicId;
            if (CaseRequestAccess.IsClinicPortalUser(_currentUser))
            {
                resolvedClinicId = _currentUser.LinkedEntityId ?? throw new ForbiddenAccessException();
                if (dentist.ClinicID.HasValue && dentist.ClinicID.Value != resolvedClinicId)
                    throw CreateCaseRequestCommandHandler.Validation("DentistID", "The selected dentist does not belong to your clinic.");
            }
            else
            {
                resolvedClinicId = clinicId ?? dentist.ClinicID
                    ?? throw CreateCaseRequestCommandHandler.Validation("ClinicID", "Clinic is required.");
            }

            if (clinicId.HasValue && dentist.ClinicID.HasValue && clinicId.Value != dentist.ClinicID.Value)
                throw CreateCaseRequestCommandHandler.Validation("ClinicID", "The selected dentist does not belong to the selected clinic.");

            var clinic = await _unitOfWork.Repository<Clinic>().GetByIdAsync(resolvedClinicId);
            if (clinic == null || clinic.IsDeleted || clinic.LabID != labId)
                throw CreateCaseRequestCommandHandler.Validation("ClinicID", "The selected clinic was not found in this lab.");

            return (resolvedClinicId, resolvedDentistId);
        }
    }

    public record AcceptCaseRequestCommand(int CaseRequestID) : IRequest<CaseRequestAcceptResultDto>;

    public class AcceptCaseRequestCommandHandler : IRequestHandler<AcceptCaseRequestCommand, CaseRequestAcceptResultDto>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public AcceptCaseRequestCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<CaseRequestAcceptResultDto> Handle(
            AcceptCaseRequestCommand request,
            CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Only submitted requests can be accepted.");

            var now = _dateTime.Now;
            var year = now.Year;
            var caseSequence = await _unitOfWork.Cases.GetNextCaseSequenceAsync(labId, year);

            var caseEntity = new Case
            {
                LabID = labId,
                CaseNumber = $"LAB{labId:D3}-{year}-{caseSequence:D5}",
                ClinicID = entity.ClinicID,
                DentistID = entity.DentistID,
                PatientID = entity.PatientID,
                PatientNameFree = entity.PatientNameFree,
                ReceivedDate = now,
                DueDate = entity.DueDate,
                Priority = entity.Priority,
                Status = CaseStatus.Received,
                ClinicalNotes = entity.ClinicalNotes,
                SpecialInstructions = entity.SpecialInstructions,
                ImpressionType = entity.ImpressionType,
                CreatedByUserID = userId
            };

            foreach (var item in entity.Items.OrderBy(i => i.SortOrder))
            {
                var product = await _unitOfWork.Repository<Product>().GetByIdAsync(item.ProductID);
                if (product == null)
                    throw CreateCaseRequestCommandHandler.Validation("ProductID", "A request product no longer exists.");

                caseEntity.CaseItems.Add(new CaseItem
                {
                    ProductID = item.ProductID,
                    ToothNumbers = item.ToothNumbers,
                    ShadeID = item.ShadeID,
                    ShadeNote = item.ShadeNote,
                    Quantity = item.Quantity,
                    UnitPrice = item.UnitPrice ?? product.BasePrice,
                    Notes = item.Notes
                });
            }

            caseEntity.TotalPrice = caseEntity.CaseItems.Sum(i => i.LineTotal);

            var defaultStages = (await _unitOfWork.Repository<WorkStageType>().FindAsync(s => s.LabID == labId))
                .OrderBy(s => s.SortOrder)
                .ToList();
            var productIds = caseEntity.CaseItems.Select(i => i.ProductID).Distinct().ToList();
            var productStages = (await _unitOfWork.Repository<ProductStage>()
                    .FindAsync(ps => productIds.Contains(ps.ProductID)))
                .ToList();

            foreach (var item in caseEntity.CaseItems)
            {
                var route = productStages
                    .Where(ps => ps.ProductID == item.ProductID)
                    .OrderBy(ps => ps.SortOrder)
                    .Select(ps => ps.StageTypeID)
                    .ToList();
                var stageIds = route.Count > 0
                    ? route
                    : defaultStages.Select(s => s.StageTypeID).ToList();

                for (var index = 0; index < stageIds.Count; index++)
                {
                    caseEntity.CaseSteps.Add(new CaseStep
                    {
                        CaseItem = item,
                        StageTypeID = stageIds[index],
                        Status = StepStatus.Pending,
                        SortOrder = index + 1
                    });
                }
            }

            await _unitOfWork.Cases.AddAsync(caseEntity);
            await _unitOfWork.SaveChangesAsync();

            entity.Status = CaseRequestStatus.Accepted;
            entity.CaseID = caseEntity.CaseID;
            entity.ReviewedByUserID = userId;
            entity.ReviewedAt = now;
            entity.RejectionReason = null;

            await _unitOfWork.SaveChangesAsync();

            return new CaseRequestAcceptResultDto
            {
                CaseID = caseEntity.CaseID,
                CaseNumber = caseEntity.CaseNumber
            };
        }
    }

    public record RejectCaseRequestCommand(int CaseRequestID, string Reason) : IRequest<bool>;

    public class RejectCaseRequestCommandHandler : IRequestHandler<RejectCaseRequestCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public RejectCaseRequestCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(RejectCaseRequestCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Only submitted requests can be rejected.");
            if (string.IsNullOrWhiteSpace(request.Reason))
                throw CreateCaseRequestCommandHandler.Validation("Reason", "Rejection reason is required.");

            entity.Status = CaseRequestStatus.Rejected;
            entity.RejectionReason = request.Reason.Trim();
            entity.ReviewedByUserID = userId;
            entity.ReviewedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record CancelCaseRequestCommand(int CaseRequestID) : IRequest<bool>;

    public class CancelCaseRequestCommandHandler : IRequestHandler<CancelCaseRequestCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public CancelCaseRequestCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(CancelCaseRequestCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            CaseRequestAccess.EnsureCanAccess(_currentUser, entity);

            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Only submitted requests can be cancelled.");

            var isOwner = entity.RequestedByUserID == userId;
            if (!isOwner
                && !await _currentUser.HasPermissionAsync("requests.update")
                && !await _currentUser.HasPermissionAsync("requests.review"))
            {
                throw new ForbiddenAccessException();
            }

            entity.Status = CaseRequestStatus.Cancelled;
            entity.ReviewedByUserID = userId;
            entity.ReviewedAt = _dateTime.Now;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record AddCaseRequestAttachmentCommand(
        int CaseRequestID,
        string FileName,
        string StoredFileName,
        string ContentType,
        long FileSize) : IRequest<int>;

    public class AddCaseRequestAttachmentCommandHandler
        : IRequestHandler<AddCaseRequestAttachmentCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public AddCaseRequestAttachmentCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(AddCaseRequestAttachmentCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            CaseRequestAccess.EnsureCanAccess(_currentUser, entity);
            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Attachments can only be added to submitted requests.");

            var attachment = new CaseRequestAttachment
            {
                CaseRequestID = entity.CaseRequestID,
                FileName = request.FileName,
                StoredFileName = request.StoredFileName,
                ContentType = request.ContentType,
                FileSize = request.FileSize
            };

            await _unitOfWork.Repository<CaseRequestAttachment>().AddAsync(attachment);
            await _unitOfWork.SaveChangesAsync();
            return attachment.AttachmentID;
        }
    }

    public record DeleteCaseRequestAttachmentCommand(int CaseRequestID, int AttachmentID) : IRequest<string?>;

    public class DeleteCaseRequestAttachmentCommandHandler
        : IRequestHandler<DeleteCaseRequestAttachmentCommand, string?>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteCaseRequestAttachmentCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<string?> Handle(DeleteCaseRequestAttachmentCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.CaseRequests.GetWithDetailsAsync(request.CaseRequestID);
            if (entity == null || entity.LabID != labId || entity.IsDeleted)
                throw new NotFoundException("CaseRequest", request.CaseRequestID);

            CaseRequestAccess.EnsureCanAccess(_currentUser, entity);
            if (entity.Status != CaseRequestStatus.Submitted)
                throw CreateCaseRequestCommandHandler.Validation("Status", "Attachments can only be removed from submitted requests.");

            var attachment = entity.Attachments.FirstOrDefault(a => a.AttachmentID == request.AttachmentID);
            if (attachment == null)
                throw new NotFoundException("CaseRequestAttachment", request.AttachmentID);

            await _unitOfWork.Repository<CaseRequestAttachment>().DeleteAsync(attachment);
            await _unitOfWork.SaveChangesAsync();
            return attachment.StoredFileName;
        }
    }
}
