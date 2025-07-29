using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class InventoryItem
{
    private InventoryItem()
    {
    } // EF Core için

    public InventoryItem(Guid shipId, int itemCode, int quantity)
    {
        ShipId = shipId;
        ItemCode = itemCode;
        Quantity = quantity;
    }

    [Key] public Guid Id { get; set; } = Guid.NewGuid();

    [Required] public int ItemCode { get; private set; }
    [ForeignKey(nameof(ItemCode))] public Item Item { get; private set; } = null!;

    [Required] public Guid ShipId { get; private set; }
    [ForeignKey(nameof(ShipId))] public Ship Ship { get; private set; } = null!;

    public int Quantity { get; set; }

    [MaxLength(2000)] public string? PropertiesJson { get; private set; }

    /// <summary>
    /// Bu stack'e yeni eşya ekler ve maksimum yığın boyutunu kontrol eder.
    /// </summary>
    /// <param name="amount">Eklenecek miktar</param>
    /// <returns>Bu stack'e eklenebilen miktar</returns>
    public int AddQuantity(int amount)
    {
        if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.");

        var maxCanAdd = Item.MaxStackSize - Quantity;
        var actualAdd = Math.Min(amount, maxCanAdd);

        if (actualAdd > 0)
        {
            Quantity += actualAdd;
        }

        return actualAdd; // Bu stack'e eklenebilen miktar
    }

    /// <summary>
    /// Bu stack'ten eşya çıkarır.
    /// </summary>
    /// <param name="amount">Çıkarılacak miktar</param>
    /// <returns>Bu stack'ten çıkarılan miktar</returns>
    public int RemoveQuantity(int amount)
    {
        if (amount <= 0) throw new ArgumentException("Miktar pozitif olmalı.");

        var actualRemove = Math.Min(amount, Quantity);
        Quantity -= actualRemove;

        return actualRemove; // Bu stack'ten çıkarılan miktar
    }

    /// <summary>
    /// Bu stack'in dolu olup olmadığını kontrol eder
    /// </summary>
    public bool IsFull => Quantity >= Item.MaxStackSize;

    /// <summary>
    /// Bu stack'e eklenebilecek maksimum miktar
    /// </summary>
    public int AvailableSpace => Math.Max(0, Item.MaxStackSize - Quantity);

    /// <summary>
    /// Bu stack'in boş olup olmadığını kontrol eder
    /// </summary>
    public bool IsEmpty => Quantity <= 0;
}