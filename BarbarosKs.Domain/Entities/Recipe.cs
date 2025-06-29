using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

/// <summary>
/// Bir eşyanın nasıl üretileceğini tanımlayan tarif.
/// </summary>
public class Recipe
{
    [Key] public int Id { get; private set; }
        
    [Required] public int ResultItemId { get; private set; }
    [ForeignKey(nameof(ResultItemId))] public Item ResultItem { get; private set; } = null!;
    public int ResultItemQuantity { get; private set; } = 1;
        
    // Bu tarifi oluşturmak için gereken malzemeler.
    public ICollection<RecipeIngredient> Ingredients { get; private set; } = new List<RecipeIngredient>();

}