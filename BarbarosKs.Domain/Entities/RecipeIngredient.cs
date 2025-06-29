using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

public class RecipeIngredient
{
    [Key] public int Id { get; private set; }

    [Required] public int RecipeId { get; private set; }
    [ForeignKey(nameof(RecipeId))] public Recipe Recipe { get; private set; } = null!;

    [Required] public int ItemId { get; private set; }
    [ForeignKey(nameof(ItemId))] public Item Item { get; private set; } = null!;

    public int RequiredQuantity { get; private set; }
}