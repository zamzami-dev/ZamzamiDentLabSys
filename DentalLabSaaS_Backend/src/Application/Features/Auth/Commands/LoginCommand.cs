using Application.DTOs;
using Domain.Interfaces.Repositories;
using MediatR;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Auth.Commands
{
    public record LoginCommand(LoginRequest Request) : IRequest<LoginResponse>;

    public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly IJwtService _jwtService;

        public LoginCommandHandler(IUserRepository userRepository, IJwtService jwtService)
        {
            _userRepository = userRepository;
            _jwtService = jwtService;
        }

        public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            var user = await _userRepository.GetByUsernameAsync(request.Request.LabId, request.Request.Username);
            if (user == null || !user.IsActive)
                throw new Application.Common.Exceptions.ForbiddenAccessException();

            // Verify password (using BCrypt or similar)
            //if (!BCrypt.Net.BCrypt.Verify(request.Request.Password, user.PasswordHash))
             //   throw new Application.Common.Exceptions.ForbiddenAccessException();

            var token = _jwtService.GenerateToken(user);
            var refreshToken = _jwtService.GenerateRefreshToken();

            return new LoginResponse
            {
                Token = token,
                RefreshToken = refreshToken,
                ExpiresAt = DateTime.Now.AddHours(8),
                User = new UserDto
                {
                    UserID = user.Id,
                    Username = user.UserName,
                    FullName = user.FullName,
                    Email = user.Email ?? "",
                    RoleId = user.RoleId,
                    LabID = user.LabID,
                    LabName = user.Lab?.LabName ?? "",
                    Permissions = GetPermissions(user.RoleId)
                }
            };
        }

        private List<string> GetPermissions(int role)
        {
            return role switch
            {
                //Domain.Enums.UserRole.SysAdmin => new() { "*" },
                //Domain.Enums.UserRole.LabAdmin => new() { "cases.*", "clinics.*", "products.*", "inventory.*", "invoices.*", "reports.*", "settings.*" },
                //Domain.Enums.UserRole.Technician => new() { "cases.read", "cases.update", "inventory.read" },
                //Domain.Enums.UserRole.Receptionist => new() { "cases.*", "clinics.*", "invoices.*", "payments.*" },
                //Domain.Enums.UserRole.ClinicPortal => new() { "cases.read", "invoices.read" },
                //Domain.Enums.UserRole.DentistPortal => new() { "cases.read" },
                _ => new()
            };
        }
    }

    public interface IJwtService
    {
        string GenerateToken(Domain.Entities.User user);
        string GenerateRefreshToken();
        bool ValidateToken(string token);
    }
}