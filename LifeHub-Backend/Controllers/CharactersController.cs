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
    public class CharactersController : ApiControllerBase
    {
        private readonly ICharacterService _characterService;

        public CharactersController(ICharacterService characterService)
        {
            _characterService = characterService;
        }

        private string UserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        [HttpGet]
        public async Task<IActionResult> GetCharacters()
        {
            var result = await _characterService.GetCharactersAsync(UserId);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetCharacter(int id)
        {
            var result = await _characterService.GetCharacterAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpPost]
        public async Task<IActionResult> CreateCharacter([FromBody] CreateCharacterDto dto)
        {
            var result = await _characterService.CreateCharacterAsync(UserId, dto);
            return ToActionResult(result);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteCharacter(int id)
        {
            var result = await _characterService.DeleteCharacterAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpGet("test-questions")]
        [AllowAnonymous]
        public IActionResult GetTestQuestions()
        {
            return Ok(_characterService.GetTestQuestions());
        }

        [HttpGet("{id:int}/daily-progress")]
        public async Task<IActionResult> GetDailyProgress(int id)
        {
            var result = await _characterService.GetDailyProgressAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}/history")]
        public async Task<IActionResult> GetCharacterHistory(int id)
        {
            var result = await _characterService.GetCharacterHistoryAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpGet("{id:int}/level-up-options")]
        public async Task<IActionResult> GetLevelUpOptions(int id)
        {
            var result = await _characterService.GetLevelUpOptionsAsync(id, UserId);
            return ToActionResult(result);
        }

        [HttpPost("{id:int}/level-up")]
        public async Task<IActionResult> ApplyLevelUp(int id, [FromBody] ApplyLevelUpDto dto)
        {
            var result = await _characterService.ApplyLevelUpAsync(id, UserId, dto);
            return ToActionResult(result);
        }
    }
}
