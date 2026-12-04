using Application.DTOs;
using Domain.Entities;
using Domain.Enums;
using Domain.Interfaces.Repositories;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace API.Controllers
{
    public record ShadeDto(int ShadeID, string System, string ShadeCode, string? Description);
    public record LookupItemDto(int Value, string Label);

    [ApiController]
    [Route("api/lookups")]
    [Authorize]
    public class LookupsController : ControllerBase
    {
        private readonly IUnitOfWork _unitOfWork;

        public LookupsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet("shades")]
        [ProducesResponseType(typeof(List<ShadeDto>), 200)]
        public async Task<ActionResult<List<ShadeDto>>> GetShades()
        {
            var shades = await _unitOfWork.Repository<ShadeGuide>().GetAllAsync();
            return Ok(shades
                .OrderBy(s => s.System)
                .ThenBy(s => s.ShadeCode)
                .Select(s => new ShadeDto(s.ShadeID, s.System, s.ShadeCode, s.Description))
                .ToList());
        }

        [HttpGet("priorities")]
        [ProducesResponseType(typeof(List<LookupItemDto>), 200)]
        public ActionResult<List<LookupItemDto>> GetPriorities() =>
            Ok(System.Enum.GetValues<Priority>()
                .Select(p => new LookupItemDto((int)p, p.ToString()))
                .ToList());

        [HttpGet("impression-types")]
        [ProducesResponseType(typeof(List<string>), 200)]
        public ActionResult<List<string>> GetImpressionTypes() =>
            Ok(new List<string> { "Digital", "Alginate", "Silicone", "PVS", "Scan" });
    }
}
