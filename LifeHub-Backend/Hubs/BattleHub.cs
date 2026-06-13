using LifeHub.DTOs;
using LifeHub.Services.Games;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace LifeHub.Hubs
{
    [Authorize]
    public class BattleHub : Hub
    {
        private readonly IBattleService _battleService;

        public BattleHub(IBattleService battleService)
        {
            _battleService = battleService;
        }

        private string UserId =>
            Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // ── Join / Leave ──────────────────────────────────────────────────────

        public async Task JoinBattle(int battleSessionId)
        {
            var group = BattleGroup(battleSessionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, group);

            var result = await _battleService.GetBattleAsync(battleSessionId, UserId);
            if (result.IsSuccess)
                await Clients.Caller.SendAsync("BattleState", result.Value);
            else
                await Clients.Caller.SendAsync("Error", result.ErrorMessage);
        }

        public async Task LeaveBattle(int battleSessionId)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, BattleGroup(battleSessionId));
        }

        // ── Challenge flow ────────────────────────────────────────────────────

        public async Task AcceptChallenge(int battleSessionId)
        {
            var result = await _battleService.AcceptChallengeAsync(UserId, battleSessionId);
            if (!result.IsSuccess)
            {
                await Clients.Caller.SendAsync("Error", result.ErrorMessage);
                return;
            }

            var group = BattleGroup(battleSessionId);
            await Groups.AddToGroupAsync(Context.ConnectionId, group);
            await Clients.Group(group).SendAsync("ChallengeAccepted", result.Value);
        }

        // ── Turn submission ───────────────────────────────────────────────────

        public async Task SubmitAction(SubmitActionDto dto)
        {
            var result = await _battleService.ProcessTurnAsync(UserId, dto);
            if (!result.IsSuccess)
            {
                await Clients.Caller.SendAsync("Error", result.ErrorMessage);
                return;
            }

            var (sessionDto, battleEnded) = result.Value;
            string group = BattleGroup(dto.BattleSessionId);

            await Clients.Group(group).SendAsync("TurnProcessed", sessionDto);

            if (battleEnded)
                await Clients.Group(group).SendAsync("BattleEnded", sessionDto);
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static string BattleGroup(int battleSessionId) => $"battle-{battleSessionId}";
    }
}
