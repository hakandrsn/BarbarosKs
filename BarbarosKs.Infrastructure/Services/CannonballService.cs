using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Domain.ValueObjects;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;

namespace BarbarosKs.Infrastructure.Services
{
    /// <summary>
    /// Cannonball sistemi yönetimi için service implementation'ı
    /// </summary>
    public class CannonballService : ICannonballService
    {
        private readonly GameDbContext _context;
        private readonly ILogger<CannonballService> _logger;

        public CannonballService(GameDbContext context, ILogger<CannonballService> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region CannonballType Management

        /// <summary>
        /// Tüm cannonball tiplerini getirir
        /// </summary>
        public async Task<IEnumerable<CannonballTypeDto>> GetAllCannonballTypesAsync()
        {
            var cannonballTypes = await _context.CannonballTypes
                .OrderBy(ct => ct.RequiredLevel)
                .ThenBy(ct => ct.BaseDamage)
                .Select(ct => MapToDto(ct))
                .ToListAsync();

            return cannonballTypes;
        }

        /// <summary>
        /// Aktif cannonball tiplerini getirir
        /// </summary>
        public async Task<IEnumerable<CannonballTypeDto>> GetActiveCannonballTypesAsync()
        {
            var cannonballTypes = await _context.CannonballTypes
                .Where(ct => ct.IsActive)
                .OrderBy(ct => ct.RequiredLevel)
                .ThenBy(ct => ct.BaseDamage)
                .Select(ct => MapToDto(ct))
                .ToListAsync();

            return cannonballTypes;
        }

        /// <summary>
        /// ID'ye göre cannonball tipi getirir
        /// </summary>
        public async Task<CannonballTypeDto?> GetCannonballTypeByIdAsync(int id)
        {
            var cannonballType = await _context.CannonballTypes
                .FirstOrDefaultAsync(ct => ct.Id == id);

            return cannonballType != null ? MapToDto(cannonballType) : null;
        }

        /// <summary>
        /// Yeni cannonball tipi oluşturur (Admin)
        /// </summary>
        public async Task<CannonballTypeDto?> CreateCannonballTypeAsync(CreateCannonballTypeRequestDto request)
        {
            try
            {
                var cannonballType = new CannonballType(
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

                _context.CannonballTypes.Add(cannonballType);
                await _context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi oluşturuldu: {Name} (ID: {Id}, Code: {Code})", 
                    cannonballType.Name, cannonballType.Id, cannonballType.Code);

                return MapToDto(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi oluşturma hatası: {Name}, Code: {Code}", request.Name, request.Code);
                return null;
            }
        }

        /// <summary>
        /// Cannonball tipini günceller (Admin)
        /// </summary>
        public async Task<CannonballTypeDto?> UpdateCannonballTypeAsync(int id, CreateCannonballTypeRequestDto request)
        {
            try
            {
                var cannonballType = await _context.CannonballTypes
                    .FirstOrDefaultAsync(ct => ct.Id == id);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {Id}", id);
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

                await _context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi güncellendi: {Name} (ID: {Id}, Code: {Code})", 
                    cannonballType.Name, cannonballType.Id, cannonballType.Code);

                return MapToDto(cannonballType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi güncelleme hatası: {Id}", id);
                return null;
            }
        }

        /// <summary>
        /// Cannonball tipini siler (Admin)
        /// </summary>
        public async Task<bool> DeleteCannonballTypeAsync(int id)
        {
            try
            {
                var cannonballType = await _context.CannonballTypes
                    .FirstOrDefaultAsync(ct => ct.Id == id);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {Id}", id);
                    return false;
                }

                cannonballType.SetActive(false);
                await _context.SaveChangesAsync();

                _logger.LogInformation("✅ Cannonball tipi pasifleştirildi: {Name} (ID: {Id})", 
                    cannonballType.Name, cannonballType.Id);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball tipi silme hatası: {Id}", id);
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
            var inventory = await _context.ShipCannonballInventory
                .Include(sci => sci.CannonballType)
                .Where(sci => sci.ShipId == shipId && sci.Quantity > 0)
                .OrderByDescending(sci => sci.CannonballType!.BaseDamage)
                .Select(sci => new ShipCannonballInventoryDto
                {
                    Id = sci.Id,
                    ShipId = sci.ShipId,
                    CannonballTypeId = sci.CannonballTypeId,
                    Quantity = sci.Quantity,
                    CreatedAt = sci.CreatedAt,
                    UpdatedAt = sci.UpdatedAt,
                    CannonballType = sci.CannonballType != null ? MapToDto(sci.CannonballType) : null
                })
                .ToListAsync();

            return inventory;
        }

        /// <summary>
        /// Ship'e cannonball ekler (satın alma)
        /// </summary>
        public async Task<bool> AddCannonballToShipAsync(Guid shipId, int cannonballTypeId, int quantity)
        {
            try
            {
                var ship = await _context.Ships
                    .Include(s => s.CannonballInventory)
                        .ThenInclude(ci => ci.CannonballType)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                var cannonballType = await _context.CannonballTypes
                    .FirstOrDefaultAsync(ct => ct.Id == cannonballTypeId && ct.IsActive);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {CannonballTypeId}", cannonballTypeId);
                    return false;
                }

                var success = ship.AddCannonballs(cannonballTypeId, quantity);
                if (success)
                {
                    await _context.SaveChangesAsync();
                    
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
                _logger.LogError(ex, "❌ Cannonball ekleme hatası: Ship={ShipId}, CannonballType={CannonballTypeId}, Quantity={Quantity}", 
                    shipId, cannonballTypeId, quantity);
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
                var ship = await _context.Ships
                    .Include(s => s.CannonballInventory)
                        .ThenInclude(ci => ci.CannonballType)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                ship.SetActiveCannonball(cannonballTypeId);
                await _context.SaveChangesAsync();

                _logger.LogInformation("✅ Aktif cannonball değiştirildi: CannonballTypeId={CannonballTypeId} → Ship: {ShipId}", 
                    cannonballTypeId, shipId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Aktif cannonball değiştirme hatası: Ship={ShipId}, CannonballTypeId={CannonballTypeId}", 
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
                var ship = await _context.Ships
                    .Include(s => s.CannonballInventory)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                ship.RemoveCannonballs(cannonballTypeId);
                await _context.SaveChangesAsync();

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
                var ship = await _context.Ships
                    .Include(s => s.CannonballInventory)
                        .ThenInclude(ci => ci.CannonballType)
                    .FirstOrDefaultAsync(s => s.Id == shipId);

                if (ship == null)
                {
                    _logger.LogWarning("❌ Ship bulunamadı: {ShipId}", shipId);
                    return false;
                }

                var success = ship.ConsumeCannonball();
                if (success)
                {
                    await _context.SaveChangesAsync();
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
                    _logger.LogInformation("✅ Cannonball satın alındı: CannonballTypeId={CannonballTypeId} x{Quantity}, Cost={Cost} → Ship: {ShipId}", 
                        request.CannonballTypeId, request.Quantity, cost, shipId);
                }
                
                return success;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball satın alma hatası: Ship={ShipId}, CannonballTypeId={CannonballTypeId}", 
                    shipId, request.CannonballTypeId);
                return false;
            }
        }

        /// <summary>
        /// Cannonball satış fiyatını hesaplar
        /// </summary>
        public async Task<int> CalculatePurchaseCostAsync(int cannonballTypeId, int quantity)
        {
            var cannonballType = await _context.CannonballTypes
                .FirstOrDefaultAsync(ct => ct.Id == cannonballTypeId);

            if (cannonballType == null) return 0;

            return cannonballType.PurchasePrice * quantity;
        }

        /// <summary>
        /// Ship'in cannonball miktarını günceller
        /// </summary>
        public async Task<bool> UpdateShipCannonballQuantityAsync(Guid shipId, int cannonballTypeId, int quantity)
        {
            try
            {
                var inventory = await _context.ShipCannonballInventory
                    .FirstOrDefaultAsync(sci => sci.ShipId == shipId && sci.CannonballTypeId == cannonballTypeId);

                if (inventory == null)
                {
                    _logger.LogWarning("❌ Ship cannonball inventory bulunamadı: ShipId={ShipId}, TypeId={TypeId}", shipId, cannonballTypeId);
                    return false;
                }

                inventory.UpdateQuantity(quantity);
                await _context.SaveChangesAsync();

                _logger.LogDebug("✅ Ship cannonball quantity güncellendi: ShipId={ShipId}, TypeId={TypeId}, Quantity={Quantity}", 
                    shipId, cannonballTypeId, quantity);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Ship cannonball quantity güncelleme hatası: ShipId={ShipId}, TypeId={TypeId}", shipId, cannonballTypeId);
                return false;
            }
        }

        /// <summary>
        /// Cannonball bonuslarını getirir
        /// </summary>
        public async Task<CannonballBonuses> GetCannonballBonusesAsync(int cannonballTypeId)
        {
            try
            {
                var cannonballType = await _context.CannonballTypes
                    .FirstOrDefaultAsync(ct => ct.Id == cannonballTypeId);

                if (cannonballType == null)
                {
                    _logger.LogWarning("❌ Cannonball tipi bulunamadı: {Id}", cannonballTypeId);
                    return new CannonballBonuses();
                }

                return cannonballType.GetBonuses();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "❌ Cannonball bonusları getirme hatası: {Id}", cannonballTypeId);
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
                var ship = await _context.Ships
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

                if (activeCannonballSlot?.ItemId == null)
                {
                    return new CannonballBonuses();
                }

                // Item'dan cannonball type'ını bul
                var item = await _context.Items
                    .FirstOrDefaultAsync(i => i.Id == activeCannonballSlot.ItemId);

                if (item == null)
                {
                    return new CannonballBonuses();
                }

                // Cannonball type'ını bul ve bonusları getir
                var cannonballType = await _context.CannonballTypes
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
        private static CannonballTypeDto MapToDto(CannonballType entity)
        {
            return new CannonballTypeDto
            {
                Id = entity.Id,
                Code = entity.Code,
                Name = entity.Name,
                Description = entity.Description,
                PrefabPath = entity.PrefabPath,
                ProjectilePrefabPath = entity.ProjectilePrefabPath,
                IconPath = entity.IconPath,
                BaseDamage = entity.BaseDamage,
                RangeBonus = entity.RangeBonus,
                AccuracyBonus = entity.AccuracyBonus,
                CriticalChanceBonus = entity.CriticalChanceBonus,
                SpeedMultiplier = entity.SpeedMultiplier,
                PurchasePrice = entity.PurchasePrice,
                SellPrice = entity.SellPrice,
                RequiredLevel = entity.RequiredLevel,
                Rarity = entity.Rarity,
                MaxStackSize = entity.MaxStackSize,
                Weight = entity.Weight,
                SpecialEffectsJson = entity.SpecialEffectsJson,
                IsActive = entity.IsActive,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt
            };
        }

        #endregion
    }
} 