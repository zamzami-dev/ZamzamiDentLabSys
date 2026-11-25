using Application.Common.Exceptions;
using Application.DTOs;
using Domain.Interfaces.Repositories;
using Domain.Interfaces.Services;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Auth.Commands
{
    public record ChangePasswordCommandRequest(ChangePasswordCommand Data) : IRequest<bool>;

    public class ChangePasswordCommandHandler : IRequestHandler<ChangePasswordCommandRequest, bool>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUser;
        private readonly IDateTimeService _dateTime;

        public ChangePasswordCommandHandler(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUser,
            IDateTimeService dateTime)
        {
            _unitOfWork = unitOfWork;
            _currentUser = currentUser;
            _dateTime = dateTime;
        }

        public async Task<bool> Handle(ChangePasswordCommandRequest request, CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId ?? throw new ForbiddenAccessException();
            var user = await _unitOfWork.Users.GetByIdAsync(userId);
            if (user == null || !user.IsActive || user.IsDeleted)
                throw new ForbiddenAccessException();

            if (string.IsNullOrWhiteSpace(request.Data.CurrentPassword) ||
                !BCrypt.Net.BCrypt.Verify(request.Data.CurrentPassword, user.PasswordHash))
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        nameof(request.Data.CurrentPassword),
                        "Current password is incorrect.")
                });

            if (string.IsNullOrWhiteSpace(request.Data.NewPassword) || request.Data.NewPassword.Length < 6)
                throw new ValidationException(new[]
                {
                    new FluentValidation.Results.ValidationFailure(
                        nameof(request.Data.NewPassword),
                        "New password must be at least 6 characters.")
                });

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Data.NewPassword);
            user.UpdatedAt = _dateTime.Now;
            await _unitOfWork.Users.UpdateAsync(user);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
