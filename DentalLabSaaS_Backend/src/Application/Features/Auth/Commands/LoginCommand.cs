using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Auth.Commands
{
    public record LoginCommand(LoginRequest Request) : IRequest<LoginResponse>;

    public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IJwtService _jwtService;

        public LoginCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork, IJwtService jwtService)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _jwtService = jwtService;
        }

        public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByUsernameAsync(request.Request.LabId, request.Request.Username);
            if (user == null || !user.IsActive || user.Role == null || !user.Role.IsActive)
                throw new Application.Common.Exceptions.ForbiddenAccessException();

            if (string.IsNullOrEmpty(user.PasswordHash) ||
                !BCrypt.Net.BCrypt.Verify(request.Request.Password, user.PasswordHash))
                throw new Application.Common.Exceptions.ForbiddenAccessException();

            user.LastLogin = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();

            var permissions = await _userRepository.GetRolePermissionsAsync(user.RoleId);
            var token = _jwtService.GenerateToken(user, permissions);
            var refreshToken = _jwtService.GenerateRefreshToken();

            return new LoginResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = DateTime.Now.AddHours(8),
                User = new UserDto
                {
                    UserID = user.Id,
                    Username = user.UserName ?? string.Empty,
                    FullName = user.FullName,
                    Email = user.Email ?? "",
                    RoleId = user.RoleId,
                    RoleName = user.Role?.Name ?? string.Empty,
                    LabID = user.LabID,
                    LabName = user.Lab?.LabName ?? "",
                    LinkedEntityID = user.LinkedEntityID,
                    LinkedEntityType = user.LinkedEntityType,
                    Permissions = permissions
                }
            };
        }
    }

    public interface IJwtService
    {
        string GenerateToken(Domain.Entities.User user, IEnumerable<string> permissions);
        string GenerateRefreshToken();
        bool ValidateToken(string token);
    }
}
