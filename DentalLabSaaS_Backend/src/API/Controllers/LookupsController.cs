using Application.Common.Shades;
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
        public async Task<ActionResult<List<ShadeDto>>> GetShades([FromQuery] string? system = null)
        {
            var shades = await _unitOfWork.Repository<ShadeGuide>().GetAllAsync();

            var filtered = string.IsNullOrWhiteSpace(system)
                ? shades
                : shades
                    .Where(s => string.Equals(s.System, system.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

            return Ok(filtered
                // Show the VITA 3D-MASTER guide first, in its official order.
                .OrderBy(s => string.Equals(s.System, Vita3DMasterShades.SystemName, StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                .ThenBy(s => Vita3DMasterShades.OrderOf(s.ShadeCode))
                .ThenBy(s => s.System)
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
