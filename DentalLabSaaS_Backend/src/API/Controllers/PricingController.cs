using API.Extensions;
using API.Filters;
using Application.DTOs;
using Application.Features.Pricing;
using Domain.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PricingController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public PricingController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("policies")]
        [Permission("pricing.view")]
        [ProducesResponseType(typeof(List<TechnicianPricingPolicyDto>), 200)]
        public async Task<ActionResult<List<TechnicianPricingPolicyDto>>> GetPolicies(
            [FromQuery] int? labId = null,
            [FromQuery] int? technicianId = null,
            [FromQuery] int? productCategoryId = null,
            [FromQuery] int? productId = null,
            [FromQuery] int? stageTypeId = null,
            [FromQuery] bool includeInactive = false)
        {
            if (!_currentUser.TryResolveLabId(labId, out var effectiveLabId))
                return Forbid();

            return Ok(await _mediator.Send(new GetPricingPoliciesQuery(
                effectiveLabId, technicianId, productCategoryId, productId, stageTypeId, includeInactive)));
        }

        [HttpPost("policies")]
        [Permission("pricing.create")]
        public async Task<ActionResult<int>> CreatePolicy([FromBody] TechnicianPricingPolicyPayload data)
        {
            return Ok(await _mediator.Send(new CreatePricingPolicyCommand(data)));
        }

        [HttpPut("policies/{id}")]
        [Permission("pricing.update")]
        public async Task<ActionResult<bool>> UpdatePolicy(int id, [FromBody] TechnicianPricingPolicyPayload data)
        {
            return Ok(await _mediator.Send(new UpdatePricingPolicyCommand(id, data)));
        }

        [HttpDelete("policies/{id}")]
        [Permission("pricing.delete")]
        public async Task<ActionResult<bool>> DeletePolicy(int id)
        {
            return Ok(await _mediator.Send(new DeletePricingPolicyCommand(id)));
        }

        [HttpPost("preview")]
        [Permission("pricing.view")]
        [ProducesResponseType(typeof(PricingPreviewDto), 200)]
        public async Task<ActionResult<PricingPreviewDto>> Preview([FromBody] PricingPreviewRequest request)
        {
            return Ok(await _mediator.Send(new GetPricingPreviewQuery(request)));
        }

        [HttpGet("cases/{caseId}/wages")]
        [Permission("pricing.view")]
        [ProducesResponseType(typeof(CaseWageSummaryDto), 200)]
        public async Task<ActionResult<CaseWageSummaryDto>> GetCaseWages(int caseId)
        {
            return Ok(await _mediator.Send(new GetCaseWageSummaryQuery(caseId)));
        }
    }
}
