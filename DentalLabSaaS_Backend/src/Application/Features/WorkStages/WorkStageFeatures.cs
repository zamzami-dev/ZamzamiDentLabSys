using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.WorkStages
{
    public record GetWorkStagesListQuery(int LabID) : IRequest<List<WorkStageDto>>;

    public class GetWorkStagesListQueryHandler : IRequestHandler<GetWorkStagesListQuery, List<WorkStageDto>>
    {
        private readonly IUnitOfWork _unitOfWork;

        public GetWorkStagesListQueryHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<List<WorkStageDto>> Handle(GetWorkStagesListQuery request, CancellationToken cancellationToken)
        {
            var stages = await _unitOfWork.Repository<WorkStageType>()
                .FindAsync(s => s.LabID == request.LabID);

            return stages
                .OrderBy(s => s.SortOrder)
                .Select(s => new WorkStageDto
                {
                    StageTypeID = s.StageTypeID,
                    StageName = s.StageName,
                    StageNameAr = s.StageNameAr,
                    DefaultDuration = s.DefaultDuration,
                    SortOrder = s.SortOrder,
                    IsQCStage = s.IsQCStage,
                    Phase = s.Phase.ToString()
                }).ToList();
        }
    }

    public record CreateWorkStageCommand(CreateWorkStageCommandData Data) : IRequest<int>;

    public class CreateWorkStageCommandData
    {
        public string StageName { get; set; } = string.Empty;
        public string? StageNameAr { get; set; }
        public short? DefaultDuration { get; set; } = 60;
        public byte SortOrder { get; set; } = 1;
        public bool IsQCStage { get; set; }
        public StagePhase Phase { get; set; } = StagePhase.Any;
    }

    public class CreateWorkStageCommandHandler : IRequestHandler<CreateWorkStageCommand, int>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public CreateWorkStageCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<int> Handle(CreateWorkStageCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            if (string.IsNullOrWhiteSpace(data.StageName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("StageName", "Stage name is required.") });

            var stage = new WorkStageType
            {
                LabID = labId,
                StageName = data.StageName.Trim(),
                StageNameAr = data.StageNameAr,
                DefaultDuration = data.DefaultDuration,
                SortOrder = data.SortOrder,
                IsQCStage = data.IsQCStage,
                Phase = data.Phase
            };

            await _unitOfWork.Repository<WorkStageType>().AddAsync(stage);
            await _unitOfWork.SaveChangesAsync();
            return stage.StageTypeID;
        }
    }

    public record UpdateWorkStageCommand(UpdateWorkStageCommandData Data) : IRequest<bool>;

    public class UpdateWorkStageCommandData : CreateWorkStageCommandData
    {
        public int StageTypeID { get; set; }
    }

    public class UpdateWorkStageCommandHandler : IRequestHandler<UpdateWorkStageCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public UpdateWorkStageCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(UpdateWorkStageCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var data = request.Data;
            var stage = await _unitOfWork.Repository<WorkStageType>().GetByIdAsync(data.StageTypeID);
            if (stage == null || stage.LabID != labId)
                throw new NotFoundException(nameof(WorkStageType), data.StageTypeID);

            if (string.IsNullOrWhiteSpace(data.StageName))
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("StageName", "Stage name is required.") });

            stage.StageName = data.StageName.Trim();
            stage.StageNameAr = data.StageNameAr;
            stage.DefaultDuration = data.DefaultDuration;
            stage.SortOrder = data.SortOrder;
            stage.IsQCStage = data.IsQCStage;
            stage.Phase = data.Phase;

            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }

    public record DeleteWorkStageCommand(int StageTypeID) : IRequest<bool>;

    public class DeleteWorkStageCommandHandler : IRequestHandler<DeleteWorkStageCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;

        public DeleteWorkStageCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
        }

        public async Task<bool> Handle(DeleteWorkStageCommand request, CancellationToken cancellationToken)
        {
            var labId = _currentUser.LabId ?? throw new ForbiddenAccessException();
            var stage = await _unitOfWork.Repository<WorkStageType>().GetByIdAsync(request.StageTypeID);
            if (stage == null || stage.LabID != labId)
                throw new NotFoundException(nameof(WorkStageType), request.StageTypeID);

            var inUse = await _unitOfWork.Repository<CaseStep>()
                .ExistsAsync(s => s.StageTypeID == request.StageTypeID);
            if (inUse)
                throw new ValidationException(new[] { new FluentValidation.Results.ValidationFailure("StageTypeID", "Cannot delete a stage that is used by case steps.") });

            await _unitOfWork.Repository<WorkStageType>().DeleteAsync(stage);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
