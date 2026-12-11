using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Cases.Commands;
using Application.Features.Cases.Queries;
using Domain.Enums;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CasesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public CasesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet]
        [Permission("cases.view")]
        [ProducesResponseType(typeof(PaginatedList<CaseListDto>), 200)]
        public async Task<ActionResult<PaginatedList<CaseListDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] CaseStatus? status = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] string? search = null)
        {
            // The effective lab id always comes from the authenticated user.
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var query = new GetCasesListQuery(effectiveLabId, status, page, pageSize, search);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Permission("cases.view")]
        [ProducesResponseType(typeof(CaseDto), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<CaseDto>> GetById(int id)
        {
            var query = new GetCaseByIdQuery(id);
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        [HttpGet("my-work")]
        [Permission("cases.steps")]
        [ProducesResponseType(typeof(System.Collections.Generic.List<MyWorkItemDto>), 200)]
        public async Task<ActionResult<System.Collections.Generic.List<MyWorkItemDto>>> GetMyWork(
            [FromQuery] string? tab = null)
        {
            var result = await _mediator.Send(new GetMyWorkQuery(tab));
            return Ok(result);
        }

        [HttpGet("{id}/events")]
        [Permission("cases.view")]
        [ProducesResponseType(typeof(System.Collections.Generic.List<CaseEventDto>), 200)]
        public async Task<ActionResult<System.Collections.Generic.List<CaseEventDto>>> GetEvents(int id)
        {
            var result = await _mediator.Send(new GetCaseEventsQuery(id));
            return Ok(result);
        }

        [HttpPost]
        [Permission("cases.create")]
        [ProducesResponseType(typeof(int), 201)]
        public async Task<ActionResult<int>> Create([FromBody] CreateCaseCommandData data)
        {
            var command = new Application.Features.Cases.Commands.CreateCaseCommand(data);
            var result = await _mediator.Send(command);
            return CreatedAtAction(nameof(GetById), new { id = result }, result);
        }

        [HttpPut("{id}")]
        [Permission("cases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateCaseCommandData data)
        {
            var result = await _mediator.Send(new UpdateCaseCommand(id, data));
            return Ok(result);
        }

        [HttpPut("{id}/status")]
        [PermissionAny("cases.update", "delivery.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> UpdateStatus(int id, [FromBody] Application.DTOs.UpdateCaseStatusCommand command)
        {
            // Note: The command record creates a new instance with the route id
            var result = await _mediator.Send(new Application.Features.Cases.Commands.UpdateCaseStatusCommand(id, command.Status, command.Remarks));
            return Ok(result);
        }

        [HttpPut("{id}/steps/{stepId:int}")]
        [Permission("cases.steps")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> UpdateStep(int id, int stepId, [FromBody] UpdateCaseStepCommandData data)
        {
            var result = await _mediator.Send(new UpdateCaseStepCommand(
                id,
                stepId,
                (StepStatus)data.Status,
                data.TechnicianID,
                data.Remarks,
                data.QCPassed,
                data.IsRework,
                data.FaultSide,
                data.ReworkFactor));
            return Ok(result);
        }

        [HttpPost("{id}/steps/{stepId:int}/claim")]
        [Permission("cases.steps")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> ClaimStep(int id, int stepId)
        {
            var result = await _mediator.Send(new ClaimCaseStepCommand(id, stepId));
            return Ok(result);
        }

        [HttpPost("{id}/steps/{stepId:int}/assign")]
        [Permission("cases.assign")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> AssignStep(int id, int stepId, [FromBody] AssignCaseStepCommandData data)
        {
            var result = await _mediator.Send(new AssignCaseStepCommand(
                id, stepId, data.TechnicianID, data.DueAt, data.Remarks));
            return Ok(result);
        }

        [HttpPost("{id}/steps")]
        [Permission("cases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> AddStep(int id, [FromBody] AddCaseStepCommandData data)
        {
            var result = await _mediator.Send(new AddCaseStepCommand(id, data));
            return Ok(result);
        }

        [HttpDelete("{id}/steps/{stepId:int}")]
        [Permission("cases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> DeleteStep(int id, int stepId)
        {
            var result = await _mediator.Send(new DeleteCaseStepCommand(id, stepId));
            return Ok(result);
        }

        [HttpPut("{id}/steps/order")]
        [Permission("cases.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> ReorderSteps(int id, [FromBody] ReorderCaseStepsCommandData data)
        {
            var result = await _mediator.Send(new ReorderCaseStepsCommand(id, data));
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Permission("cases.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            var command = new DeleteCaseCommand(id);
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        [HttpGet("dashboard/{labId}")]
        [Permission("dashboard.view")]
        [ProducesResponseType(typeof(CaseDashboardDto), 200)]
        public async Task<ActionResult<CaseDashboardDto>> GetDashboard(int labId)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            var query = new GetDashboardDataQuery(effectiveLabId);
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
