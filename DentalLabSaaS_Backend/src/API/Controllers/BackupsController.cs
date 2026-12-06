using API.Filters;
using Application.Common.Interfaces;
using Application.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BackupsController : ControllerBase
    {
        private readonly IBackupService _backupService;

        public BackupsController(IBackupService backupService)
        {
            _backupService = backupService;
        }

        [HttpGet]
        [Permission("backups.view")]
        [ProducesResponseType(typeof(IReadOnlyList<BackupFileDto>), 200)]
        public ActionResult<IReadOnlyList<BackupFileDto>> GetList()
        {
            return Ok(_backupService.ListBackups());
        }

        [HttpPost("run")]
        [Permission("backups.create")]
        [ProducesResponseType(typeof(BackupResultDto), 200)]
        public async Task<ActionResult<BackupResultDto>> Run([FromQuery] string? label = null)
        {
            var result = await _backupService.CreateBackupAsync(label);
            if (!result.Success)
                return BadRequest(result);
            return Ok(result);
        }

        [HttpDelete("{fileName}")]
        [Permission("backups.delete")]
        public ActionResult<bool> Delete(string fileName)
        {
            return Ok(_backupService.DeleteBackup(fileName));
        }
    }
}
