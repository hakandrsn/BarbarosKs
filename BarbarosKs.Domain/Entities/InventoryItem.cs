using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class InventoryItem
{
    private InventoryItem()
    {
    } // EF Core için

    public InventoryItem(Guid shipId, int itemId, int quantity)
    {
        ShipId = shipId;
        ItemId = itemId;
        Quantity = quantity;
    }

    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required] public int ItemId { get; private set; }
    [ForeignKey(nameof(ItemId))] public Item Item { get; private set; } = null!;

    [Required] public Guid ShipId { get; private set; }
    [ForeignKey(nameof(ShipId))] public Ship Ship { get; private set; } = null!;


    public int Quantity { get; private set; }

    /// <summary>
    /// Bu yığına yeni eşya ekler ve maksimum yığın boyutunu kontrol eder.
    /// </summary>
    public void AddQuantity(int amount)
    {
        if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.");
        if (Quantity + amount > Item.MaxStackSize)
            throw new InvalidOperationException("Maksimum yığın boyutuna ulaşıldı.");

        Quantity += amount;
    }
    
    /// <summary>
    /// Bu yığından eşya çıkarır.
    /// </summary>
    public void RemoveQuantity(int amount)
    {
        if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.");
        if (Quantity < amount) throw new InvalidOperationException("Yetersiz miktar.");
            
        Quantity -= amount;
    }
}