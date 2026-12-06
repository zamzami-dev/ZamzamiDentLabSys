using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Pricing
{
    // ---------------------------------------------------------------------
    // Case types (أنواع التركيبات)
    // ---------------------------------------------------------------------

    public record GetCaseTypesQuery(int LabID, bool IncludeInactive = false) : IRequest<List<CaseTypeDto>>;

    public class GetCaseTypesQueryHandler : IRequestHandler<GetCaseTypesQuery, List<CaseTypeDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetCaseTypesQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<CaseTypeDto>> Handle(GetCaseTypesQuery request, CancellationToken cancellationToken)
        {
            var types = (await _unitOfWork.Repository<CaseType>()
                    .FindAsync(t => t.LabID == request.LabID && !t.IsDeleted))
                .Where(t => request.IncludeInactive || t.IsActive)
                .OrderBy(t => t.Name)
                .ToList();

            var ids = types.Select(t => t.CaseTypeID).ToList();
            var caseCounts = (await _unitOfWork.Repository<Case>()
                    .FindAsync(c => c.LabID == request.LabID && c.CaseTypeID.HasValue &&
                                    ids.Contains(c.CaseTypeID.Value) && !c.IsDeleted))
                .GroupBy(c => c.CaseTypeID!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
            var policyCounts = (await _unitOfWork.Repository<TechnicianPricingPolicy>()
                    .FindAsync(p => p.LabID == request.LabID && p.CaseTypeID.HasValue &&
                                    ids.Contains(p.CaseTypeID.Value) && !p.IsDeleted))
                .GroupBy(p => p.CaseTypeID!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            return types.Select(t => new CaseTypeDto
            {
                CaseTypeID = t.CaseTypeID,
                Name = t.Name,
                Code = t.Code,
                Description = t.Description,
                IsActive = t.IsActive,
                CaseCount = caseCounts.TryGetValue(t.CaseTypeID, out var cc) ? cc : 0,
                PolicyCount = policyCounts.TryGetValue(t.CaseTypeID, out var pc) ? pc : 0
            }).ToList();
        }
    }

    public record CreateCaseTypeCommand(CaseTypePayload Data) : IRequest<int>;

    public class CreateCaseTypeCommandHandler : IRequestHandler<CreateCaseTypeCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateCaseTypeCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateCaseTypeCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;

            if (string.IsNullOrWhiteSpace(data.Name))
                throw new ValidationException(new[] { "Case type name is required." });

            var name = data.Name.Trim();
            var duplicate = await _unitOfWork.Repository<CaseType>()
                .ExistsAsync(t => t.LabID == labId && !t.IsDeleted && t.Name == name);
            if (duplicate)
                throw new ValidationException(new[] { "A case type with the same name already exists." });

            var entity = new CaseType
            {
                LabID = labId,
                Name = name,
                Code = string.IsNullOrWhiteSpace(data.Code) ? null : data.Code.Trim(),
                Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim(),
                IsActive = data.IsActive
            };

            await _unitOfWork.Repository<CaseType>().AddAsync(entity);
            await _unitOfWork.SaveChangesAsync();
            return entity.CaseTypeID;
        }
    }

    public record UpdateCaseTypeCommand(int CaseTypeID, CaseTypePayload Data) : IRequest<bool>;

    public class UpdateCaseTypeCommandHandler : IRequestHandler<UpdateCaseTypeCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateCaseTypeCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateCaseTypeCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.Repository<CaseType>().GetByIdAsync(request.CaseTypeID);
            if (entity == null || entity.IsDeleted || entity.LabID != labId)
                throw new NotFoundException(nameof(CaseType), request.CaseTypeID);

            var data = request.Data;
            if (string.IsNullOrWhiteSpace(data.Name))
                throw new ValidationException(new[] { "Case type name is required." });

            var name = data.Name.Trim();
            var duplicate = await _unitOfWork.Repository<CaseType>()
                .ExistsAsync(t => t.LabID == labId && !t.IsDeleted &&
                                  t.CaseTypeID != request.CaseTypeID && t.Name == name);
            if (duplicate)
                throw new ValidationException(new[] { "A case type with the same name already exists." });

            entity.Name = name;
            entity.Code = string.IsNullOrWhiteSpace(data.Code) ? null : data.Code.Trim();
            entity.Description = string.IsNullOrWhiteSpace(data.Description) ? null : data.Description.Trim();
            entity.IsActive = data.IsActive;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteCaseTypeCommand(int CaseTypeID) : IRequest<bool>;

    public class DeleteCaseTypeCommandHandler : IRequestHandler<DeleteCaseTypeCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteCaseTypeCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteCaseTypeCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var entity = await _unitOfWork.Repository<CaseType>().GetByIdAsync(request.CaseTypeID);
            if (entity == null || entity.IsDeleted || entity.LabID != labId)
                throw new NotFoundException(nameof(CaseType), request.CaseTypeID);

            var inUseByCases = await _unitOfWork.Repository<Case>()
                .ExistsAsync(c => c.LabID == labId && !c.IsDeleted &&
                                  c.CaseTypeID == request.CaseTypeID);
            if (inUseByCases)
                throw new ValidationException(new[]
                {
                    "Cannot delete a case type that is already used by cases. Deactivate it instead."
                });

            var policies = (await _unitOfWork.Repository<TechnicianPricingPolicy>()
                    .FindAsync(p => p.LabID == labId && p.CaseTypeID == request.CaseTypeID && !p.IsDeleted))
                .ToList();
            foreach (var policy in policies)
            {
                policy.IsDeleted = true;
                policy.DeletedAt = DateTime.UtcNow;
            }

            entity.IsDeleted = true;
            entity.DeletedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
