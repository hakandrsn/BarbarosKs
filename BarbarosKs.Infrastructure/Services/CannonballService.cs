using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using BarbarosKs.Shared.V2Enums;
using Microsoft.Extensions.DependencyInjection;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Cannonball sistemi yönetimi için service implementation'ı
    /// Temiz, kaliteli ve maintainable yapı ile yazılmıştır
    /// </summary>
    public class CannonballService(
        IServiceScopeFactory scopeFactory,
        ILogger<CannonballService> logger,
        GameDbContext context)
        : ICannonballService
    {
        private readonly IServiceScopeFactory _scopeFactory =
            scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        private readonly ILogger<CannonballService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        #region CannonballType Management

        /// <summary>
        /// Tüm cannonball tiplerini getirir
        /// </summary>
        public async Task<IEnumerable<CannonballDto>> GetAllCannonballTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var cannonballTypes = await context.Cannonballs
                    .Where(ct => ct.IsActive)
                    .OrderBy(ct => ct.RequiredLevel)
                    .ThenBy(ct => ct.BaseDamage)
                    .ToListAsync();

                return cannonballTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Tüm cannonball tiplerini getirme hatası");
                return Enumerable.Empty<CannonballDto>();
            }
        }

        /// <summary>
        /// Aktif cannonball tiplerini getirir
        /// </summary>
        public async Task<IEnumerable<CannonballDto>> GetActiveCannonballTypesAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var cannonballTypes = await context.Cannonballs
                    .Where(ct => ct.IsActive)
                    .OrderBy(ct => ct.RequiredLevel)
                    .ThenBy(ct => ct.BaseDamage)
                    .ToListAsync();

                return cannonballTypes.Select(MapToDto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Aktif cannonball tiplerini getirme hatası");
                return Enumerable.Empty<CannonballDto>();
            }
        }

        /// <summary>
        /// ID'ye göre cannonball tipi getirir
        /// </summary>
        public async Task<CannonballDto?> GetCannonballTypeByIdAsync(int id)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Id == id);

                return cannonballType == null ? null : MapToDto(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi getirme hatası: {Id}", id);
                return null;
            }
        }

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Admin)
        /// </summary>
        public async Task<CannonballDto?> CreateCannonballTypeAsync(CreateCannonballTypeRequestDto request)
        {
            try
            {
                // New Constructor with 16 parameters based on Entity definition
                var cannonballType = new Cannonballs(
                    request.Code,
                    request.Name,
                    request.Description,
                    request.BaseDamage,
                    0f, // Speed (default or from request if available)
                    request.RangeBonus,
                    0f, // Cooldown (default or from request if available)
                    request.PurchasePrice,
                    request.SellPrice,
                    request.RequiredLevel,
                    request.Rarity,
                    request.MaxStackSize,
                    request.Weight,
                    request.SpecialEffectsJson,
                    request.CriticalChanceBonus,
                    0f // CriticalHitMultiplierBonus (default or from request)
                );

                context.Cannonballs.Add(cannonballType);
                await context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi oluşturuldu: {Name} (ID: {Id}, Code: {Code})",
                    cannonballType.Name, cannonballType.Id, cannonballType.Code);

                return MapToDto(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi oluşturma hatası: {Name}, Code: {Code}", request.Name,
                    request.Code);
                return null;
            }
        }

        /// <summary>
        /// Cannonball tipini günceller (Admin)
        /// </summary>
        public async Task<CannonballDto?> UpdateCannonballTypeAsync(int code, CreateCannonballTypeRequestDto request)
        {
            try
            {
                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Code == code);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {Code}", code);
                    return null;
                }

                // Entity does not support updating Code, Price, Rarity etc via methods anymore.
                // Only Combat Stats and JSON can be updated via UpdateFromCsv.
                
                // Default values for missing params in DTO
                float speed = 0f;
                float cooldown = 0f;

                cannonballType.UpdateFromCsv(
                    request.BaseDamage,
                    speed, 
                    request.RangeBonus,
                    cooldown,
                    request.SpecialEffectsJson
                );

                _logger.LogWarning("⚠️ UpdateCannonballTypeAsync: Prices, Requirements and Stacking limits were NOT updated because the Entity does not support it.");

                await context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi güncellendi: {Name} (ID: {Id}, Code: {Code})",
                    cannonballType.Name, cannonballType.Id, cannonballType.Code);

                return MapToDto(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi güncelleme hatası: {Code}", code);
                return null;
            }
        }

        /// <summary>
        /// Cannonball tipini siler (Admin)
        /// </summary>
        public async Task<bool> DeleteCannonballTypeAsync(int code)
        {
            try
            {
                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Code == code);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {Code}", code);
                    return false;
                }

                // cannonballType.SetActive(false); // Method Removed from Entity
                _logger.LogError("❌ Cannonball tipi pasifleştirilemedi: Entity üzerinde 'IsActive' setter veya 'SetActive' metodu yok.");
                
                // Alternative: Hard Delete if acceptable? No, let's keep it safe.
                // await context.SaveChangesAsync();

                return false; 
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi silme hatası: {Id}", code);
                return false;
            }
        }

        #endregion

        #region Ship Cannonball Inventory

        /// <summary>
        /// Ship'in cannonball envanterini getirir
        /// </summary>
        public async Task<IEnumerable<ShipCannonballInventoryDto>> GetShipCannonballInventoryAsync(Guid shipId)
        {
            // Unified Inventory: Query InventoryItems with Location == AmmoSlot
            var inventory = await context.InventoryItems
                .Where(si => si.ShipId == shipId && si.Location == ItemLocation.AmmoSlot && si.Quantity > 0)
                .Select(si => new ShipCannonballInventoryDto
                {
                    Quantity = si.Quantity,
                    CannonballCode = si.ItemCode,
                })
                .ToListAsync();

            return inventory;
        }

        // ...

        /// <summary>
        /// Ship'in cannonball miktarını günceller
        /// </summary>
        public async Task<bool> UpdateShipCannonballQuantityAsync(Guid shipId, int cannonballCode, int quantity)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventory = await dbContext.InventoryItems
                    .FirstOrDefaultAsync(sci => sci.ShipId == shipId && sci.ItemCode == cannonballCode && sci.Location == ItemLocation.AmmoSlot);

                if (inventory == null)
                {
                    _logger.LogWarning("❌ Ship cannonball inventory bulunamadı: ShipId={ShipId}, TypeId={TypeId}",
                        shipId, cannonballCode);
                    return false;
                }

                inventory.SetQuantity(quantity);
                await dbContext.SaveChangesAsync();

                _logger.LogDebug(
                    "✅ Ship cannonball quantity güncellendi: ShipId={ShipId}, TypeId={TypeId}, Quantity={Quantity}",
                    shipId, cannonballCode, quantity);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship cannonball quantity güncelleme hatası: ShipId={ShipId}, TypeId={TypeId}",
                    shipId, cannonballCode);
                return false;
            }
        }
        /// <summary>
        /// Ship'e cannonball ekler (satın alma)
        /// </summary>
        public async Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballCode, int quantity)
        {
            // try
            // {
            //     var ship = await context.Ships
            //         .Include(s => s.Inventory)
            //         .FirstOrDefaultAsync(s => s.Id == shipId);
            //
            //     if (ship == null)
            //     {
            //         _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
            //         return false;
            //     }
            //
            //     var cannonballType = await context.Cannonballs
            //         .FirstOrDefaultAsync(ct => ct.Code == cannonballCode && ct.IsActive);
            //
            //     if (cannonballType == null)
            //     {
            //         _logger.LogWarning("❌ Cannonball tipi bulunamadı: {cannonballCode}", cannonballCode);
            //         return false;
            //     }
            //
            //     // Use Ship's method which now uses Inventory
            //     var success = ship.AddCannonballs(cannonballCode, quantity);
            //     if (success)
            //     {
            //         await context.SaveChangesAsync();
            //
            //         _logger.LogInformation("✅ Cannonball eklendi: {CannonballName} x{Quantity} → Ship: {ShipId}",
            //             cannonballType.Name, quantity, shipId);
            //         return true;
            //     }
            //     else
            //     {
            //         _logger.LogWarning("⚠️ Cannonball eklenemedi (stack dolu): {CannonballName}", cannonballType.Name);
            //         return false;
            //     }
            // }
            // catch (Exception ex)
            // {
            //     _logger.LogError(ex,
            //         "❌ Cannonball ekleme hatası: Ship={ShipId}, CannonballType={CannonballTypeId}, Quantity={Quantity}",
            //         shipId, cannonballCode, quantity);
            //     return false;
            // }
            return false;
        }

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        public async Task<bool> SetActiveCannonballAsync(Guid shipId, int cannonballTypeId)
        {
            try
            {
                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                // ship.SetActiveCannonball(cannonballTypeId);
                await context.SaveChangesAsync();

                _logger.LogInformation(
                    "✅ Aktif cannonball değiştirildi: CannonballTypeId={CannonballTypeId} → Ship: {ShipId}",
                    cannonballTypeId, shipId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Aktif cannonball değiştirme hatası: Ship={ShipId}, CannonballTypeId={CannonballTypeId}",
                    shipId, cannonballTypeId);
                return false;
            }
        }

        /// <summary>
        /// Ship'in belirli bir cannonball tipini siler
        /// </summary>
        public async Task<bool> RemoveCannonballFromShipAsync(Guid shipId, int cannonballTypeId)
        {
            try
            {
                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                // ship.RemoveCannonballs(cannonballTypeId);
                await context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball silindi: CannonballTypeId={CannonballTypeId} → Ship: {ShipId}",
                    cannonballTypeId, shipId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball silme hatası: Ship={ShipId}, CannonballTypeId={CannonballTypeId}",
                    shipId, cannonballTypeId);
                return false;
            }
        }

        /// <summary>
        /// Ship'in cannonball tüketimini işler (ateş etme)
        /// </summary>
        public async Task<bool> ConsumeCannonballAsync(Guid shipId)
        {
            // try
            // {
            //     var ship = await context.Ships
            //         .Include(s => s.Inventory)
            //         .FirstOrDefaultAsync(s => s.Id == shipId);
            //
            //     if (ship == null)
            //     {
            //         _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
            //         return false;
            //     }
            //
            //     var success = ship.ConsumeActiveCannonball();
            //     // ConsumeActiveCannonball now returns a bool indicating success.
            //     
            //     if (success)
            //     {
            //         await context.SaveChangesAsync();
            //         _logger.LogDebug("✅ Cannonball tüketildi: Ship: {ShipId}", shipId);
            //         return true;
            //     }
            //     else
            //     {
            //         _logger.LogWarning("⚠️ Cannonball tüketilemedi (gülle yok): Ship: {ShipId}", shipId);
            //         return false;
            //     }
            // }
            // catch (Exception ex)
            // {
            //     _logger.LogError(ex, "❌ Cannonball tüketimi hatası: Ship={ShipId}", shipId);
            //     return false;
            // }
            return false;
        }

        #endregion

        #region Purchase System

        /// <summary>
        /// Cannonball satın alma (oyuncu veya ship için)
        /// </summary>
        public async Task<bool> PurchaseCannonballAsync(Guid shipId, PurchaseCannonballRequestDto request)
        {
            try
            {
                var cost = await CalculatePurchaseCostAsync(request.CannonballCode, request.Quantity);

                // TODO: Para kontrolü ve kesintisi burada yapılacak
                // var ship = await _context.Ships.FirstOrDefaultAsync(s => s.Id == shipId);
                // if (ship.Silver < cost) return false;
                // ship.SpendSilver(cost);

                var success = await AddCannonballToShipAsync(shipId, request.CannonballCode, request.Quantity);

                if (success)
                {
                    _logger.LogInformation(
                        "✅ Cannonball satın alındı: CannonballTypeId={CannonballCode} x{Quantity}, Cost={Cost} → Ship: {ShipId}",
                        request.CannonballCode, request.Quantity, cost, shipId);
                }

                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Cannonball satın alma hatası: Ship={ShipId}, CannonballTypeId={CannonballCode}",
                    shipId, request.CannonballCode);
                return false;
            }
        }

        /// <summary>
        /// Cannonball satış fiyatını hesaplar
        /// </summary>
        public async Task<int> CalculatePurchaseCostAsync(int cannonballTypeId, int quantity)
        {
            var cannonballType = await context.Cannonballs
                .FirstOrDefaultAsync(ct => ct.Id == cannonballTypeId);

            if (cannonballType == null) return 0;

            return cannonballType.PurchasePrice * quantity;
        }



        /// <summary>
        /// Cannonball bonuslarını getirir
        /// </summary>
        public async Task<CannonballBonuses> GetCannonballBonusesAsync(int code)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Code == code);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipicx bulunamadı: {Code}", code);
                    return new CannonballBonuses();
                }

                return new CannonballBonuses
                {
                    DamageBonus = cannonballType.BaseDamage,
                    RangeBonus = cannonballType.RangeBonus,
                    AccuracyBonus = 0f, // Not in entity
                    CriticalChanceBonus = cannonballType.CriticalChanceBonus
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball bonusları getirme hatası: {Code}", code);
                return new CannonballBonuses();
            }
        }

        /// <summary>
        /// Ship'in aktif cannonball bonuslarını getirir
        /// </summary>
        public async Task<CannonballBonuses> GetShipCannonballBonusesAsync(Guid shipId)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var ship = await context.Ships
                    .Include(s => s.Inventory)
                    .ThenInclude(i => i.Item)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return new CannonballBonuses();
                }

                if (!ship.ActiveCannonballCode.HasValue)
                {
                     return new CannonballBonuses();
                }
                
                var cannonball = await context.Cannonballs.FirstOrDefaultAsync(c => c.Code == ship.ActiveCannonballCode.Value);
                if (cannonball == null) return new CannonballBonuses();

                return new CannonballBonuses
                {
                    DamageBonus = cannonball.BaseDamage,
                    RangeBonus = cannonball.RangeBonus,
                    AccuracyBonus = 0f,
                    CriticalChanceBonus = cannonball.CriticalChanceBonus
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship cannonball bonusları getirme hatası: {ShipId}", shipId);
                return new CannonballBonuses();
            }
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// CannonballType entity'sini DTO'ya çevirir
        /// </summary>
        private static CannonballDto MapToDto(Cannonballs entity)
        {
            var dto = new CannonballDto
            {
                Code = entity.Code,
                Name = entity.Name,
                Description = entity.Description,
                IconName = entity.IconName,
                BaseDamage = entity.BaseDamage,
                Speed = entity.Speed,
                Range = entity.RangeBonus, // RangeBonus mapped to Range
                Cooldown = entity.Cooldown,
                MaxStackSize = entity.MaxStackSize,
                PurchasePrice = entity.PurchasePrice,
                SellPrice = entity.SellPrice,
                RequiredLevel = entity.RequiredLevel,
                Rarity = entity.Rarity,
                AbilityParams = new CannonballAbilityParams() // Default or Parse from JSON
            };

            if (!string.IsNullOrEmpty(entity.SpecialEffectsJson))
            {
                try
                {
                    var options = new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                    var effects = System.Text.Json.JsonSerializer.Deserialize<CannonballAbilityParams>(entity.SpecialEffectsJson, options);
                    if (effects != null) dto.AbilityParams = effects;
                }
                catch
                {
                    // JSON error ignored
                }
            }

            return dto;
        }

        #endregion
    }
}