using API.Filters;
using API.Services;
using Application.DTOs;
using Application.Features.Labs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LabsController : ControllerBase
    {
        private const long MaxLogoSize = 5 * 1024 * 1024;
        // Allow a little room above the logo limit so oversized uploads get a
        // clean validation message instead of an aborted connection.
        private const long MaxLogoRequestSize = 10 * 1024 * 1024;
        private const string LogoFolder = "labs";
        private static readonly string[] AllowedLogoExtensions = { ".png", ".jpg", ".jpeg", ".jfif", ".webp" };
        private static readonly string[] AllowedLogoContentTypes =
        {
            "image/png", "image/jpeg", "image/jpg", "image/pjpeg", "image/webp"
        };

        private readonly IMediator _mediator;
        private readonly IFileStorageService _fileStorage;

        public LabsController(IMediator mediator, IFileStorageService fileStorage)
        {
            _mediator = mediator;
            _fileStorage = fileStorage;
        }

        [HttpGet("current")]
        [Permission("settings.view")]
        [ProducesResponseType(typeof(LabSettingsDto), 200)]
        public async Task<ActionResult<LabSettingsDto>> GetCurrent()
        {
            return Ok(await _mediator.Send(new GetCurrentLabQuery()));
        }

        [HttpPut("current")]
        [Permission("settings.update")]
        public async Task<ActionResult<bool>> UpdateCurrent([FromBody] UpdateLabSettingsCommand data)
        {
            return Ok(await _mediator.Send(new UpdateCurrentLabCommand(data)));
        }

        [HttpPost("current/logo")]
        [Permission("settings.update")]
        [RequestSizeLimit(MaxLogoRequestSize)]
        [ProducesResponseType(typeof(LabSettingsDto), 200)]
        public async Task<ActionResult<LabSettingsDto>> UploadLogo([FromForm] IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file was uploaded." });

            if (file.Length > MaxLogoSize)
                return BadRequest(new { message = "Logo exceeds the 5 MB limit." });

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var contentType = (file.ContentType ?? string.Empty).ToLowerInvariant();
            if (!AllowedLogoExtensions.Contains(extension) || !AllowedLogoContentTypes.Contains(contentType))
                return BadRequest(new { message = "Only PNG, JPG, JPEG, or WEBP images are allowed." });

            var before = await _mediator.Send(new GetCurrentLabQuery());
            var storedFileName = await _fileStorage.SaveAsync(file, LogoFolder);
            var logoUrl = $"/uploads/{LogoFolder}/{storedFileName}";

            try
            {
                await _mediator.Send(new UpdateCurrentLabLogoCommand(logoUrl));
            }
            catch
            {
                await _fileStorage.DeleteAsync(LogoFolder, storedFileName);
                throw;
            }

            await DeleteLocalLogoAsync(before.LogoURL);
            return Ok(await _mediator.Send(new GetCurrentLabQuery()));
        }

        [HttpDelete("current/logo")]
        [Permission("settings.update")]
        [ProducesResponseType(typeof(LabSettingsDto), 200)]
        public async Task<ActionResult<LabSettingsDto>> DeleteLogo()
        {
            var before = await _mediator.Send(new GetCurrentLabQuery());
            await _mediator.Send(new UpdateCurrentLabLogoCommand(null));
            await DeleteLocalLogoAsync(before.LogoURL);
            return Ok(await _mediator.Send(new GetCurrentLabQuery()));
        }

        private async Task DeleteLocalLogoAsync(string? logoUrl)
        {
            if (string.IsNullOrWhiteSpace(logoUrl))
                return;

            var prefix = $"/uploads/{LogoFolder}/";
            if (!logoUrl.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return;

            var storedFileName = Path.GetFileName(logoUrl);
            if (!string.IsNullOrWhiteSpace(storedFileName))
                await _fileStorage.DeleteAsync(LogoFolder, storedFileName);
        }
    }
}
