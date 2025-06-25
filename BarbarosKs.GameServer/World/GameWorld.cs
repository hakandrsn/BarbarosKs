// GameServer/World/GameWorld.cs

using System.Collections.Concurrent;
using System.Numerics;
using BarbarosKs.GameServer.Models;

namespace BarbarosKs.GameServer.World;

public class GameWorld
{
    private readonly ConcurrentDictionary<string, Player> _players = new();
    private readonly object _worldLock = new();

    public void AddPlayer(Player player)
    {
        _players.TryAdd(player.Id, player);
    }

    public void RemovePlayer(string playerId)
    {
        _players.TryRemove(playerId, out _);
    }

    public bool TryGetPlayer(string playerId, out Player player)
    {
        return _players.TryGetValue(playerId, out player!);
    }

    public IEnumerable<Player> GetPlayers()
    {
        return _players.Values.ToList();
    }

    public object GetWorldState()
    {
        return new
        {
            Players = GetPlayers().Select(p => new
            {
                p.Id,
                p.Name,
                p.Position,
                p.CurrentHullDurability
            }),
            Timestamp = DateTime.UtcNow
        };
    }

    public async Task<ActionResult> ProcessPlayerAction(Player player, PlayerActionData actionData)
    {
        return actionData.ActionType switch
        {
            "attack" => await ProcessAttackAction(player, actionData),
            "heal" => await ProcessHealAction(player, actionData),
            "interact" => await ProcessInteractAction(player, actionData),
            _ => new ActionResult { Success = false, Message = "Unknown action type" }
        };
    }

    private async Task<ActionResult> ProcessAttackAction(Player player, PlayerActionData actionData)
    {
        if (actionData.TargetId == null || !TryGetPlayer(actionData.TargetId, out var target))
            return new ActionResult { Success = false, Message = "Target out of range or not found" };
        var distance = Vector3.Distance(player.Position, target.Position);
        if (!(distance <= 2.0f)) // Saldırı menzili
            return new ActionResult { Success = false, Message = "Target out of range or not found" };
        target.CurrentHullDurability -= 10f;
        if (target.CurrentHullDurability <= 0)
        {
            target.CurrentHullDurability = 0;
            // Player defeated logic
        }

        return new ActionResult
        {
            Success = true,
            Message = "Attack successful",
            Data = new { AttackerId = player.Id, TargetId = target.Id, Damage = 10, NewHealth = target.CurrentHullDurability }
        };

    }

    private async Task<ActionResult> ProcessHealAction(Player player, PlayerActionData actionData)
    {
        if (!(player.CurrentHullDurability < 100f))
            return new ActionResult { Success = false, Message = "CurrentHullDurability already full" };
        player.CurrentHullDurability = Math.Min(100f, player.CurrentHullDurability + 20f);
        return new ActionResult
        {
            Success = true,
            Message = "Heal successful",
            Data = new { PlayerId = player.Id, NewHealth = player.CurrentHullDurability }
        };

    }

    private async Task<ActionResult> ProcessInteractAction(Player player, PlayerActionData actionData)
    {
        // Etkileşim mantığı buraya gelecek
        return new ActionResult
        {
            Success = true,
            Message = "Interaction processed",
            Data = new { PlayerId = player.Id, Position = actionData.Position }
        };
    }

    public void Update()
    {
        lock (_worldLock)
        {
            // Dünya güncellemesi mantığı
            // Örnek: AI düşmanları güncelle, çevre olayları vs.
        }
    }
}