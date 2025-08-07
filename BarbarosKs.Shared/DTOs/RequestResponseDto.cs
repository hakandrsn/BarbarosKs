using System;
using System.Collections.Generic;
using BarbarosKs.Shared.DTOs.player;
using BarbarosKs.Shared.DTOs.stats;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Shared.DTOs
{
    /// <summary>
    /// Common Request/Response DTOs
    /// </summary>

    // Connection Requests
    public class ConnectionRequestDto
    {
        public Guid AccountId { get; set; }
        public Guid ShipId { get; set; }
        public string? PreferredRegion { get; set; }
    }

    public class DisconnectRequestDto
    {
        public Guid PlayerId { get; set; }
        public string? Reason { get; set; }
    }

    // Combat Requests
    public class AttackRequestDto
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
    }

    public class CombatRequestDto
    {
        public Guid AttackerShipId { get; set; }
        public Guid TargetShipId { get; set; }
        public string AttackType { get; set; } = string.Empty;
    }

    // Auth Requests
    public class RegisterRequestDto
    {
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class LoginRequestDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class RefreshTokenRequestDto
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    // Item Requests
    public class CreateItemRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int ItemCode { get; set; }
        public ItemType Type { get; set; }
        public ItemCategoryCode Category { get; set; }
        public ItemRarity Rarity { get; set; }
        public int Weight { get; set; }
        public int Value { get; set; }
        public Dictionary<string, object> Properties { get; set; } = new Dictionary<string, object>();
    }

    public class HireCrewRequestDto
    {
        public Guid ShipId { get; set; }
        public int CrewTypeId { get; set; }
        public int Quantity { get; set; }
    }

    // Cannonball Requests
    public class PurchaseCannonballRequestDto
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    public class SetActiveCannonballRequestDto
    {
        public Guid PlayerId { get; set; }
        public int CannonballCode { get; set; }
    }

    public class CreateCannonballTypeRequestDto
    {
        public int Code { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int BaseDamage { get; set; } = 50;
        public float RangeBonus { get; set; } = 0f;
        public float AccuracyBonus { get; set; } = 0f;
        public float CriticalChanceBonus { get; set; } = 0f;
        public float SpeedMultiplier { get; set; } = 1f;
        public int PurchasePrice { get; set; } = 100;
        public int SellPrice { get; set; } = 50;
        public int RequiredLevel { get; set; } = 1;
        public ItemRarity Rarity { get; set; } = ItemRarity.Common;
        public int MaxStackSize { get; set; } = 100;
        public int Weight { get; set; } = 2;
        public string SpecialEffectsJson { get; set; } = "{}";
    }

    public class AmmoRequestDto
    {
        public Guid ShipId { get; set; }
        public int CannonballCode { get; set; }
        public int Quantity { get; set; }
    }

    // Responses
    public class ConnectionResponseDto
    {
        public bool Success { get; set; }
        public string ServerId { get; set; } = string.Empty;
        public string ServerHost { get; set; } = string.Empty;
        public int ServerPort { get; set; }
        public string SessionId { get; set; } = string.Empty;
        public long ConnectionTime { get; set; }
        public PlayerSessionDto? PlayerSession { get; set; }
        public ShipStatsDto? ShipStats { get; set; }
    }

    public class AttackResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int Damage { get; set; }
        public bool IsCritical { get; set; }
        public bool IsHit  { get; set; }
    }

    public class AuthResponseDto
    {
        public bool Success { get; set; }
        public string Token { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AddItemResponseDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public InventoryItemDto? Item { get; set; }
        public int NewQuantity { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int TotalRequested { get; set; }
        public int TotalAdded { get; set; }
        public int RemainingNotAdded { get; set; }
        public int StacksCreated { get; set; }
        public int StacksUpdated { get; set; }
        public List<InventoryItemDto> CreatedStacks { get; set; } = new List<InventoryItemDto>();
        public List<InventoryItemDto> UpdatedStacks { get; set; } = new List<InventoryItemDto>();
    }
}