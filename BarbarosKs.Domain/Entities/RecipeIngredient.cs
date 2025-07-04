using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

/// <summary>
/// Bir tarif için gerekli malzemeyi tanımlar
/// </summary>
public class RecipeIngredient
{
    private RecipeIngredient() { }

    public RecipeIngredient(int recipeId, int itemId, int requiredQuantity)
    {
        RecipeId = recipeId;
        ItemId = itemId;
        RequiredQuantity = requiredQuantity;
    }

    [Key] public int Id { get; private set; }

    [Required] public int RecipeId { get; private set; }
    [ForeignKey(nameof(RecipeId))] public Recipe Recipe { get; private set; } = null!;

    [Required] public int ItemId { get; private set; }
    [ForeignKey(nameof(ItemId))] public Item Item { get; private set; } = null!;

    public int RequiredQuantity { get; private set; }

    /// <summary>
    /// Gerekli miktar günceller
    /// </summary>
    public void UpdateQuantity(int newQuantity)
    {
        RequiredQuantity = Math.Max(1, newQuantity);
    }
}