using LifeHub.DTOs;
using LifeHub.Services.Games;
using LifeHub.Utilidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace LifeHub.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class BattlesController : ApiControllerBase
    {
        private readonly IBattleService _battleService;

        public BattlesController(IBattleService battleService)
        {
            _battleService = battleService;
        }

        private string UserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpPost("bot")]
        public async Task<IActionResult> StartBotBattle([FromBody] StartBotBattleDto dto)
        {
            var result = await _battleService.StartBotBattleAsync(UserId, dto);
            return ToActionResult(result);
        }

        [HttpPost("challenge")]
        public async Task<IActionResult> ChallengePlayer([FromBody] ChallengePlayerDto dto)
        {
            var result = await _battleService.ChallengePlayerAsync(UserId, dto);
            return ToActionResult(result);
        }

        [HttpPut("{id:int}/accept")]
        public async Task<IActionResult> AcceptChallenge(int id)
        {
            var result = await _battleService.AcceptChallengeAsync(UserId, id);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBattle(int id)
        {
            var result = await _battleService.GetBattleAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpGet("history")]
        public async Task<IActionResult> GetBattleHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            if (pageSize > 50) pageSize = 50;
            var result = await _battleService.GetBattleHistoryAsync(UserId, page, pageSize);
            return ToActionResult(result);
        }

        [HttpPost("action")]
        public async Task<IActionResult> SubmitAction([FromBody] SubmitActionDto dto)
        {
            var result = await _battleService.ProcessTurnAsync(UserId, dto);
            if (!result.IsSuccess) return ToActionResult(result);

            var (sessionDto, battleEnded) = result.Value;
            return Ok(new { session = sessionDto, battleEnded });
        }
    }
}
