using API.Extensions;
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

        // ============================ Categories ============================

        [HttpGet("categories")]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(IEnumerable<ExpenseCategoryDto>), 200)]
        public async Task<ActionResult<IEnumerable<ExpenseCategoryDto>>> GetCategories([FromQuery] int? labId = null)
        {
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetExpenseCategoriesQuery(id)));
        }

        [HttpPost("categories")]
        [Permission("expenses.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> CreateCategory([FromBody] CreateExpenseCategoryCommandData data)
        {
            if (!_currentUser.TryApplyLabId(0, out var id)) return Forbid();
            return Ok(await _mediator.Send(new CreateExpenseCategoryCommand(id, data)));
        }

        [HttpPut("categories/{id}")]
        [Permission("expenses.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> UpdateCategory(int id, [FromBody] UpdateExpenseCategoryCommandData data)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            data.ExpenseCategoryID = id;
            return Ok(await _mediator.Send(new UpdateExpenseCategoryCommand(data, labId)));
        }

        [HttpDelete("categories/{id}")]
        [Permission("expenses.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> DeleteCategory(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new DeleteExpenseCategoryCommand(id, labId)));
        }

        // ============================ Expenses ============================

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
            if (!_currentUser.TryResolveLabId(labId, out var id)) return Forbid();
            return Ok(await _mediator.Send(new GetExpenseListQuery(id, categoryId, search, page, pageSize)));
        }

        [HttpGet("{id}")]
        [Permission("expenses.view")]
        [ProducesResponseType(typeof(ExpenseDto), 200)]
        public async Task<ActionResult<ExpenseDto>> GetById(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            var expense = await _mediator.Send(new GetExpenseByIdQuery(id, labId));
            if (expense == null) return NotFound();
            return Ok(expense);
        }

        [HttpPost]
        [Permission("expenses.create")]
        [ProducesResponseType(typeof(int), 200)]
        public async Task<ActionResult<int>> Create([FromBody] CreateExpenseCommandData data)
        {
            if (!_currentUser.TryApplyLabId(data.LabID, out var labId)) return Forbid();
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new CreateExpenseCommand(data)));
        }

        [HttpPut("{id}")]
        [Permission("expenses.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Update(int id, [FromBody] UpdateExpenseCommandData data)
        {
            if (!_currentUser.TryResolveLabId(data.LabID, out var labId)) return Forbid();
            data.ExpenseID = id;
            data.LabID = labId;
            data.UserID = _currentUser.UserId;
            return Ok(await _mediator.Send(new UpdateExpenseCommand(data)));
        }

        [HttpDelete("{id}")]
        [Permission("expenses.delete")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Delete(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new DeleteExpenseCommand(id, labId, _currentUser.UserId)));
        }

        [HttpPost("{id}/cancel")]
        [Permission("expenses.update")]
        [ProducesResponseType(typeof(bool), 200)]
        public async Task<ActionResult<bool>> Cancel(int id)
        {
            if (!_currentUser.TryResolveLabId(null, out var labId)) return Forbid();
            return Ok(await _mediator.Send(new CancelExpenseCommand(id, labId, _currentUser.UserId)));
        }
    }
}
