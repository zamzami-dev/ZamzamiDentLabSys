using Application.Common.Exceptions;
using Application.Common.Security;
using Application.DTOs;
using Domain.Entities;
using Domain.Interfaces.Repositories;
using MediatR;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.Features.Auth.Commands
{
    public record RefreshTokenCommand(string RefreshToken) : IRequest<LoginResponse>;

    public class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, LoginResponse>
    {
        private readonly IUserRepository _userRepository;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IJwtService _jwtService;

        public RefreshTokenCommandHandler(
            IUserRepository userRepository,
            IUnitOfWork unitOfWork,
            IJwtService jwtService)
        {
            _userRepository = userRepository;
            _unitOfWork = unitOfWork;
            _jwtService = jwtService;
        }

        public async Task<LoginResponse> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                throw new ValidationException(new[] { "Refresh token is required." });

            var hash = TokenHasher.Hash(request.RefreshToken);
            var stored = (await _unitOfWork.Repository<RefreshToken>()
                    .FindAsync(r => r.TokenHash == hash))
                .FirstOrDefault();

            if (stored == null || stored.RevokedAt.HasValue || stored.ExpiresAt <= DateTime.UtcNow)
                throw new ValidationException(new[] { "Invalid or expired refresh token." });

            var user = await _userRepository.GetByIdWithRoleAsync(stored.UserID);
            if (user == null || user.IsDeleted || !user.IsActive ||
                user.Role == null || !user.Role.IsActive || user.LabID != stored.LabID)
                throw new ValidationException(new[] { "The account linked to this refresh token is no longer active." });

            var permissions = await _userRepository.GetRolePermissionsAsync(user.RoleId);
            var token = _jwtService.GenerateToken(user, permissions);
            var newRefreshToken = _jwtService.GenerateRefreshToken();

            // Rotate: the presented token is revoked and linked to its replacement.
            stored.RevokedAt = DateTime.UtcNow;
            stored.ReplacedByTokenHash = TokenHasher.Hash(newRefreshToken);

            await _unitOfWork.Repository<RefreshToken>().AddAsync(new RefreshToken
            {
                UserID = user.Id,
                LabID = user.LabID,
                TokenHash = stored.ReplacedByTokenHash,
                ExpiresAt = DateTime.UtcNow.AddDays(14),
                CreatedAt = DateTime.UtcNow
            });
            await _unitOfWork.SaveChangesAsync();

            return new LoginResponse
            {
                Token = token,
                RefreshToken = newRefreshToken,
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

    public record RevokeRefreshTokenCommand(string RefreshToken) : IRequest<bool>;

    public class RevokeRefreshTokenCommandHandler
        : IRequestHandler<RevokeRefreshTokenCommand, bool>
    {
        private readonly IUnitOfWork _unitOfWork;

        public RevokeRefreshTokenCommandHandler(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        public async Task<bool> Handle(RevokeRefreshTokenCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken)) return false;

            var hash = TokenHasher.Hash(request.RefreshToken);
            var stored = (await _unitOfWork.Repository<RefreshToken>()
                    .FindAsync(r => r.TokenHash == hash && r.RevokedAt == null))
                .FirstOrDefault();
            if (stored == null) return false;

            stored.RevokedAt = DateTime.UtcNow;
            await _unitOfWork.SaveChangesAsync();
            return true;
        }
    }
}
