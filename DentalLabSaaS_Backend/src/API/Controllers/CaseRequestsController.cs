using API.Filters;
using API.Services;
using Application.DTOs;
using Application.Features.CaseRequests;
using Application.Features.Cases.Queries;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CaseRequestsController : ControllerBase
    {
        private const long MaxAttachmentSize = 20 * 1024 * 1024;

        private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif", ".bmp",
            ".pdf", ".stl", ".ply", ".obj", ".zip", ".rar", ".7z", ".doc", ".docx"
        };

        private readonly IMediator _mediator;
        private readonly IFileStorageService _fileStorage;

        public CaseRequestsController(IMediator mediator, IFileStorageService fileStorage)
        {
            _mediator = mediator;
            _fileStorage = fileStorage;
        }

        [HttpGet]
        [Permission("requests.view")]
        [ProducesResponseType(typeof(PaginatedList<CaseRequestListDto>), 200)]
        public async Task<ActionResult<PaginatedList<CaseRequestListDto>>> GetList(
            [FromQuery] CaseRequestStatus? status = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var result = await _mediator.Send(new GetCaseRequestsListQuery(status, search, page, pageSize));
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Permission("requests.view")]
        [ProducesResponseType(typeof(CaseRequestDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<CaseRequestDto>> GetById(int id)
        {
            return Ok(await _mediator.Send(new GetCaseRequestByIdQuery(id)));
        }

        [HttpPost]
        [Permission("requests.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateCaseRequestCommandData data)
        {
            var result = await _mediator.Send(new CreateCaseRequestCommand(data));
            return CreatedAtAction(nameof(GetById), new { id = result }, result);
        }

        [HttpPut("{id}")]
        [Permission("requests.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] CreateCaseRequestCommandData data)
        {
            return Ok(await _mediator.Send(new UpdateCaseRequestCommand(id, data)));
        }

        [HttpPost("{id}/accept")]
        [Permission("requests.review")]
        [ProducesResponseType(typeof(CaseRequestAcceptResultDto), 200)]
        public async Task<ActionResult<CaseRequestAcceptResultDto>> Accept(int id)
        {
            return Ok(await _mediator.Send(new AcceptCaseRequestCommand(id)));
        }

        [HttpPost("{id}/reject")]
        [Permission("requests.review")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Reject(int id, [FromBody] RejectCaseRequestCommandData data)
        {
            return Ok(await _mediator.Send(new RejectCaseRequestCommand(id, data.Reason)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("requests.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(await _mediator.Send(new CancelCaseRequestCommand(id)));
        }

        [HttpPost("{id}/attachments")]
        [Permission("requests.update")]
        [RequestSizeLimit(MaxAttachmentSize)]
        [ProducesResponseType(typeof(CaseRequestAttachmentDto), 200)]
        public async Task<ActionResult<CaseRequestAttachmentDto>> UploadAttachment(int id, [FromForm] IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file was uploaded." });

            if (file.Length > MaxAttachmentSize)
                return BadRequest(new { message = "File exceeds the 20 MB limit." });

            var extension = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
                return BadRequest(new { message = "This file type is not allowed." });

            var storedFileName = await _fileStorage.SaveAsync(file, CaseRequestMapping.AttachmentFolder);
            try
            {
                var attachmentId = await _mediator.Send(new AddCaseRequestAttachmentCommand(
                    id,
                    Path.GetFileName(file.FileName),
                    storedFileName,
                    string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType,
                    file.Length));

                return Ok(new CaseRequestAttachmentDto
                {
                    AttachmentID = attachmentId,
                    FileName = Path.GetFileName(file.FileName),
                    ContentType = file.ContentType,
                    FileSize = file.Length,
                    Url = CaseRequestMapping.AttachmentUrl(storedFileName),
                    CreatedAt = DateTime.UtcNow
                });
            }
            catch
            {
                await _fileStorage.DeleteAsync(CaseRequestMapping.AttachmentFolder, storedFileName);
                throw;
            }
        }

        [HttpDelete("{id}/attachments/{attachmentId}")]
        [Permission("requests.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> DeleteAttachment(int id, int attachmentId)
        {
            var storedFileName = await _mediator.Send(new DeleteCaseRequestAttachmentCommand(id, attachmentId));
            if (!string.IsNullOrWhiteSpace(storedFileName))
                await _fileStorage.DeleteAsync(CaseRequestMapping.AttachmentFolder, storedFileName);

            return Ok(true);
        }
    }
}
