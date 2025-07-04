using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BarbarosKs.Domain.Entities;

/// <summary>
/// Bir eşyanın nasıl üretileceğini tanımlayan tarif.
/// </summary>
public class Recipe
{
    private Recipe() { }

    public Recipe(int resultItemId, int resultItemQuantity = 1, string? name = null, string? description = null)
    {
        ResultItemId = resultItemId;
        ResultItemQuantity = resultItemQuantity;
        Name = name ?? string.Empty;
        Description = description ?? string.Empty;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
        IsActive = true;
    }

    [Key] public int Id { get; private set; }
    
    [MaxLength(200)] public string Name { get; private set; } = string.Empty; // Tarif adı
    [MaxLength(500)] public string Description { get; private set; } = string.Empty; // Açıklama
    
    [Required] public int ResultItemId { get; private set; }
    [ForeignKey(nameof(ResultItemId))] public Item ResultItem { get; private set; } = null!;
    public int ResultItemQuantity { get; private set; } = 1;
    
    // Üretim gereksinimleri
    public int RequiredLevel { get; private set; } = 1; // Gerekli seviye
    public int CraftingTime { get; private set; } = 0; // Üretim süresi (saniye)
    public int SkillRequirement { get; private set; } = 0; // Gerekli beceri seviyesi
    
    // Bu tarifi oluşturmak için gereken malzemeler.
    public ICollection<RecipeIngredient> Ingredients { get; private set; } = new List<RecipeIngredient>();
    
    // Metadata
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public bool IsActive { get; private set; } = true;
    
    /// <summary>
    /// Malzeme ekler
    /// </summary>
    public void AddIngredient(int itemId, int quantity)
    {
        var ingredient = new RecipeIngredient(Id, itemId, quantity);
        Ingredients.Add(ingredient);
        UpdatedAt = DateTime.UtcNow;
    }
    
    /// <summary>
    /// Tarif bilgilerini günceller
    /// </summary>
    public void UpdateInfo(string? name = null, string? description = null)
    {
        if (!string.IsNullOrEmpty(name))
            Name = name;
        if (!string.IsNullOrEmpty(description))
            Description = description;
        UpdatedAt = DateTime.UtcNow;
    }
    
    /// <summary>
    /// Tarifi aktif/pasif yapar
    /// </summary>
    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        UpdatedAt = DateTime.UtcNow;
    }
    
    /// <summary>
    /// Temel malzeme dönüşümü için recipe oluşturur
    /// </summary>
    public static Recipe CreateBasicRecipe(int resultItemId, int resultQuantity = 1, string name = "")
    {
        return new Recipe(resultItemId, resultQuantity, name, $"{name} üretimi için temel tarif");
    }
    
    /// <summary>
    /// Gelişmiş üretim için recipe oluşturur
    /// </summary>
    public static Recipe CreateAdvancedRecipe(int resultItemId, int resultQuantity, string name, 
        int requiredLevel, int craftingTime = 0)
    {
        var recipe = new Recipe(resultItemId, resultQuantity, name, $"{name} üretimi - Seviye {requiredLevel} gerekli")
        {
            RequiredLevel = requiredLevel,
            CraftingTime = craftingTime
        };
        return recipe;
    }
}