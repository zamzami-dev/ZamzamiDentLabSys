using Application.DTOs;
using Application.Features.Auth.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuthController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), 200)]
        [ProducesResponseType(401)]
        public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
        {
            var command = new LoginCommand(request);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(LoginResponse), 200)]
        [ProducesResponseType(400)]
        public async Task<ActionResult<LoginResponse>> Refresh([FromBody] RefreshTokenRequest request)
        {
            var result = await _mediator.Send(new RefreshTokenCommand(request.RefreshToken));
            return Ok(result);
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<ActionResult<bool>> Logout([FromBody] RefreshTokenRequest request)
        {
            return Ok(await _mediator.Send(new RevokeRefreshTokenCommand(request.RefreshToken)));
        }

        [HttpPost("change-password")]
        [Authorize]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> ChangePassword([FromBody] ChangePasswordCommand request)
        {
            var result = await _mediator.Send(new ChangePasswordCommandRequest(request));
            return Ok(result);
        }
    }
}