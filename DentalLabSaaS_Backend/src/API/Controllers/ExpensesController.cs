using API.Filters;
using Application.DTOs;
using Application.Features.Expenses.Commands;
using Application.Features.Expenses.Queries;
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
    public class ExpensesController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserService _currentUser;

        public ExpensesController(IMediator mediator, ICurrentUserService currentUser)
        {
            _mediator = mediator;
            _currentUser = currentUser;
        }

        [HttpGet("categories")]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(IEnumerable<ExpenseCategoryDto>), 200)]
        public async Task<ActionResult<IEnumerable<ExpenseCategoryDto>>> GetCategories([FromQuery] int? labId = null)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetExpenseCategoriesQuery(id.Value)));
        }

        [HttpGet]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(IEnumerable<ExpenseDto>), 200)]
        public async Task<ActionResult<IEnumerable<ExpenseDto>>> GetList(
            [FromQuery] int? labId = null,
            [FromQuery] int? categoryId = null,
            [FromQuery] string? search = null,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 25)
        {
            var id = labId ?? _currentUser.LabId;
            if (!id.HasValue) return Forbid();
            return Ok(await _mediator.Send(new GetExpenseListQuery(id.Value, categoryId, search, page, pageSize)));
        }

        [HttpPost]
        [Permission("expenses.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateExpenseCommandData data)
        {
            if (data.LabID == 0) data.LabID = _currentUser.LabId ?? 0;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateExpenseCommand(data)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("expenses.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            return Ok(await _mediator.Send(new CancelExpenseCommand(id, _currentUser.UserId)));
        }
    }
}
