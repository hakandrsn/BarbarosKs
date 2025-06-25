using BarbarosKs.core.Enums;

namespace BarbarosKs.core.DTOs;

public class ShipStatsRequestDto
{
    public Guid ShipId { get; set; }
    public Dictionary<ShipStatType, float> Stats { get; set; } = new Dictionary<ShipStatType, float>();
}

public class ShipStatsResponseDto
{
    public Guid ShipId { get; set; }
    public bool Success { get; set; }
    public string Message { get; set; }
    public Dictionary<ShipStatType, float> CurrentStats { get; set; } = new Dictionary<ShipStatType, float>();
}
