using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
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
        public async Task<IEnumerable<CannonballTypeDto>> GetAllCannonballTypesAsync()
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
                return Enumerable.Empty<CannonballTypeDto>();
            }
        }

        /// <summary>
        /// Aktif cannonball tiplerini getirir
        /// </summary>
        public async Task<IEnumerable<CannonballTypeDto>> GetActiveCannonballTypesAsync()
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
                return Enumerable.Empty<CannonballTypeDto>();
            }
        }

        /// <summary>
        /// ID'ye göre cannonball tipi getirir
        /// </summary>
        public async Task<CannonballTypeDto?> GetCannonballTypeByIdAsync(int id)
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
        public async Task<CannonballTypeDto?> CreateCannonballTypeAsync(CreateCannonballTypeRequestDto request)
        {
            try
            {
                var cannonballType = new Cannonballs(
                    request.Code,
                    request.Name,
                    request.Description
                );

                cannonballType.UpdateStats(
                    request.BaseDamage,
                    request.RangeBonus,
                    request.AccuracyBonus,
                    request.CriticalChanceBonus
                );

                cannonballType.UpdatePricing(request.PurchasePrice, request.SellPrice);
                cannonballType.UpdateRequirements(request.RequiredLevel, request.Rarity);
                cannonballType.UpdateStacking(request.MaxStackSize, request.Weight);
                cannonballType.UpdateSpecialEffects(request.SpecialEffectsJson);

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
        public async Task<CannonballTypeDto?> UpdateCannonballTypeAsync(int code, CreateCannonballTypeRequestDto request)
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

                // Code güncelleme (prefab path'ler otomatik güncellenir)
                cannonballType.UpdateCode(request.Code);

                cannonballType.UpdateStats(
                    request.BaseDamage,
                    request.RangeBonus,
                    request.AccuracyBonus,
                    request.CriticalChanceBonus
                );

                cannonballType.UpdatePricing(request.PurchasePrice, request.SellPrice);
                cannonballType.UpdateRequirements(request.RequiredLevel, request.Rarity);
                cannonballType.UpdateStacking(request.MaxStackSize, request.Weight);
                cannonballType.UpdateSpecialEffects(request.SpecialEffectsJson);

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

                cannonballType.SetActive(false);
                await context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi pasifleştirildi: {Name} (ID: {Id})",
                    cannonballType.Name, cannonballType.Id);

                return true;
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
            var inventory = await context.Ships
                .Where(s => s.Id == shipId)
                .SelectMany(s => s.ShipCannonballs)
                .Where(scb => scb.Quantity > 0)
                .Select(scb => new ShipCannonballInventoryDto
                {
                    Quantity = scb.Quantity,
                    CannonballCode = scb.CannonballCode,
                })
                .ToListAsync();

            return inventory;
        }

        /// <summary>
        /// Ship'e cannonball ekler (satın alma)
        /// </summary>
        public async Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballCode, int quantity)
        {
            try
            {
                var ship = await context.Ships
                    .Include(s => s.ShipCannonballs)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Code == cannonballCode && ct.IsActive);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {cannonballCode}", cannonballCode);
                    return false;
                }

                var success = ship.AddCannonballs(cannonballCode, quantity);
                if (success)
                {
                    await context.SaveChangesAsync();

                    _logger.LogInformation("✅ Cannonball eklendi: {CannonballName} x{Quantity} → Ship: {ShipId}",
                        cannonballType.Name, quantity, shipId);
                    return true;
                }
                else
                {
                    _logger.LogWarning("⚠️ Cannonball eklenemedi (stack dolu): {CannonballName}", cannonballType.Name);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Cannonball ekleme hatası: Ship={ShipId}, CannonballType={CannonballTypeId}, Quantity={Quantity}",
                    shipId, cannonballCode, quantity);
                return false;
            }
        }

        /// <summary>
        /// Ship'in aktif cannonball tipini değiştirir
        /// </summary>
        public async Task<bool> SetActiveCannonballAsync(Guid shipId, int cannonballTypeId)
        {
            try
            {
                var ship = await context.Ships
                    .Include(s => s.ShipCannonballs)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                ship.SetActiveCannonball(cannonballTypeId);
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
                    .Include(s => s.ShipCannonballs)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                ship.RemoveCannonballs(cannonballTypeId);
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
            try
            {
                var ship = await context.Ships
                    .Include(s => s.ShipCannonballs)
                    .ThenInclude(ci => ci.CannonballCode)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                var success = ship.ConsumeCannonball();
                if (success)
                {
                    await context.SaveChangesAsync();
                    _logger.LogDebug("✅ Cannonball tüketildi: Ship: {ShipId}", shipId);
                    return true;
                }
                else
                {
                    _logger.LogWarning("⚠️ Cannonball tüketilemedi (gülle yok): Ship: {ShipId}", shipId);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tüketimi hatası: Ship={ShipId}", shipId);
                return false;
            }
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
                var cost = await CalculatePurchaseCostAsync(request.CannonballTypeId, request.Quantity);

                // TODO: Para kontrolü ve kesintisi burada yapılacak
                // var ship = await _context.Ships.FirstOrDefaultAsync(s => s.Id == shipId);
                // if (ship.Silver < cost) return false;
                // ship.SpendSilver(cost);

                var success = await AddCannonballToShipAsync(shipId, request.CannonballTypeId, request.Quantity);

                if (success)
                {
                    _logger.LogInformation(
                        "✅ Cannonball satın alındı: CannonballTypeId={CannonballTypeId} x{Quantity}, Cost={Cost} → Ship: {ShipId}",
                        request.CannonballTypeId, request.Quantity, cost, shipId);
                }

                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "❌ Cannonball satın alma hatası: Ship={ShipId}, CannonballTypeId={CannonballTypeId}",
                    shipId, request.CannonballTypeId);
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
        /// Ship'in cannonball miktarını günceller
        /// </summary>
        public async Task<bool> UpdateShipCannonballQuantityAsync(Guid shipId, int cannonballCode, int quantity)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<GameDbContext>();

                var inventory = await dbContext.ShipCannonballs
                    .FirstOrDefaultAsync(sci => sci.ShipId == shipId && sci.CannonballCode == cannonballCode);

                if (inventory == null)
                {
                    _logger.LogWarning("❌ Ship cannonball inventory bulunamadı: ShipId={ShipId}, TypeId={TypeId}",
                        shipId, cannonballCode);
                    return false;
                }

                inventory.UpdateQuantity(quantity);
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

                return cannonballType.GetBonuses();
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
                    .Include(s => s.Equipment)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return new CannonballBonuses();
                }

                // Aktif cannonball slot'unu bul
                var activeCannonballSlot = ship.Equipment
                    .FirstOrDefault(e => e.SlotType == EquipmentSlotType.ActiveCannonball);

                if (activeCannonballSlot?.ItemCode == null)
                {
                    return new CannonballBonuses();
                }

                // Item'dan cannonball type'ını bul
                var item = await context.Items
                    .FirstOrDefaultAsync(i => i.Code == activeCannonballSlot.ItemCode);

                if (item == null)
                {
                    return new CannonballBonuses();
                }

                // Cannonball type'ını bul ve bonusları getir
                var cannonballType = await context.Cannonballs
                    .FirstOrDefaultAsync(ct => ct.Code == item.Code);

                return cannonballType?.GetBonuses() ?? new CannonballBonuses();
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
        private static CannonballTypeDto MapToDto(Cannonballs entity)
        {
            return new CannonballTypeDto
            {
                Code = entity.Code,
                Name = entity.Name,
                Description = entity.Description,
                // IconPath = entity.IconPath,
                BaseDamage = entity.BaseDamage,
                RangeBonus = entity.RangeBonus,
                CriticalChanceBonus = entity.CriticalChanceBonus,
                SpeedMultiplier = entity.SpeedMultiplier,
                PurchasePrice = entity.PurchasePrice,
                SellPrice = entity.SellPrice,
                RequiredLevel = entity.RequiredLevel,
                Rarity = entity.Rarity.ToString(),
                MaxStackSize = entity.MaxStackSize,
                Weight = entity.Weight,
                SpecialEffectsJson = entity.SpecialEffectsJson,
                IconName = entity.IconName
            };
        }

        #endregion
    }
}