using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Shared.DTOs;

namespace BarbarosKs.Infrastructure.Services
{
    public class PlayerService(
        GameDbContext context,
        ILogger<PlayerService> logger,
        IPlayerStatsService playerStatsService) : IPlayerService
    {
        /// <summary>
        /// Belirtilen hesaba ait oyuncunun profilini ve sahip olduğu tüm gemilerin özet listesini getirir.
        /// </summary>
        public async Task<CharacterSelectionDto?> GetCharacterSelectionDataAsync(Guid accountId)
        {
            logger.LogInformation("Karakter verisi çekiliyor: AccountId={AccountId}", accountId);

            // Hesaba bağlı oyuncu karakterini ve o oyuncuya bağlı gemileri tek bir sorguda,
            // verimli bir şekilde çekiyoruz (Eager Loading).
            var player = await context.Players
                .AsNoTracking() // Sadece veri okuyacağımız için performansı artırır.
                .Include(p => p.Ships)
                .FirstOrDefaultAsync(p => p.AccountId == accountId);

            if (player == null)
            {
                return null; // Bu hesaba ait bir oyuncu karakteri henüz oluşturulmamış.
            }

            // Entity'leri DTO'lara dönüştürüyoruz.
            // Bu dönüşüm için AutoMapper kütüphanesi şiddetle tavsiye edilir. Şimdilik manuel yapıyoruz.

            // DİKKAT: Burada PlayerDto değil, daha zengin olan PlayerProfileDto kullanıyoruz.
            var playerProfileDto = new PlayerProfileDto
            {
                Id = player.Id,
                Username = player.Username,
                AvatarUrl = player.AvatarUrl,
                StatusMessage = player.StatusMessage,
            };

            var shipSummaryDtos = player.Ships.Select(ship => new ShipDetailDto
            {
                Id = ship.Id,
                Name = ship.Name,
                Level = ship.Level,
                IsActive = ship.IsActive
            }).ToList();

            return new CharacterSelectionDto
            {
                PlayerProfile = playerProfileDto,
                Ships = shipSummaryDtos
            };
        }

        /// <summary>
        /// Bir oyuncunun sahip olduğu belirli bir geminin tüm detaylarını getirir.
        /// </summary>
        public async Task<Ship?> GetShipDetailsAsync(Guid accountId, Guid shipId)
        {
            // Güvenlik kontrolü: İstenen geminin, isteği yapan oyuncuya ait olduğunu doğruluyoruz.
            // Tüm ilişkili verileri de çekiyoruz (Crew, Equipment, Hold)
            var ship = await context.Ships
                .AsNoTracking()
                .Include(s => s.Crew)
                .Include(s => s.ShipCannonballs)
                .Include(s => s.Equipment)
                .ThenInclude(e => e.Item)
                .Include(s => s.Hold)
                .ThenInclude(h => h.Item)
                .FirstOrDefaultAsync(s => s.Id == shipId && s.Player != null && s.Player.AccountId == accountId);

            return ship;

            // Entity'yi tam detaylı ShipDetailDto'ya dönüştür.
            // return new ShipDetailDto
            // {
            //     // --- TEMEL BİLGİLER ---
            //     Id = ship.Id,
            //     Name = ship.Name,
            //     Type = ship.Type,
            //     Level = ship.Level,
            //     CurrentHull = ship.CurrentHull,
            //     MaxHull = ship.MaxHull,
            //     IsActive = ship.IsActive,
            //
            //     // --- POZİSYON VE ROTASYON ---
            //     PositionX = ship.PositionX,
            //     PositionY = ship.PositionY,
            //     PositionZ = ship.PositionZ,
            //     RotationX = ship.RotationX,
            //     RotationY = ship.RotationY,
            //     RotationZ = ship.RotationZ,
            //     RotationW = ship.RotationW,
            //
            //     // --- TEMEL STATLAR ---
            //     CurrentVigor = ship.CurrentVigor,
            //     MaxVigor = ship.MaxVigor,
            //
            //     // --- SAVAŞ STATLARı ---
            //     AttackPower = ship.AttackPower,
            //     Armor = ship.Armor,
            //     Speed = ship.Speed,
            //     Maneuverability = ship.Maneuverability,
            //     CannonPower = ship.CannonPower,
            //     HitRate = ship.HitRate,
            //     CriticalHitChance = ship.CriticalHitChance,
            //     CriticalHitDamage = ship.CriticalHitDamage,
            //     SkillPower = ship.SkillPower,
            //     SkillCooldownReduction = ship.SkillCooldownReduction,
            //     DodgeChance = ship.DodgeChance,
            //
            //     // --- ŞİFA TOPU STATLARı ---
            //     HealingPower = ship.HealingPower,
            //     HealingCannonPower = ship.HealingCannonPower,
            //     HealingHitRate = ship.HealingHitRate,
            //     HealingCriticalChance = ship.HealingCriticalChance,
            //     HealingCriticalMultiplier = ship.HealingCriticalMultiplier,
            //     HealingRange = ship.HealingRange,
            //
            //     // --- TİCARET VE KEŞİF STATLARı ---
            //     TradeCapacity = ship.TradeCapacity,
            //     ExplorationRange = ship.ExplorationRange,
            //
            //     // --- İLERLEME ---
            //     Experience = ship.Experience,
            //     RequiredExperienceForNextLevel = ship.RequiredExperienceForNextLevel,
            //
            //     // --- PARA ---
            //     Gold = ship.Gold,
            //     Silver = ship.Silver,
            //
            //     // --- DURUM ---
            //     IsInCombat = ship.IsInCombat,
            //     IsDocked = ship.IsDocked,
            //
            //     // --- AMBAR SİSTEMİ ---
            //     MaxHoldWeight = ship.MaxHoldWeight,
            //     Hold = ship.Hold.Select(h => new InventoryItemDto
            //     {
            //         Id = h.Id,
            //         ShipId = h.ShipId,
            //         ItemId = h.ItemId,
            //         Quantity = h.Quantity,
            //         Item = h.Item != null ? new ItemDto
            //         {
            //             Id = h.Item.Id,
            //             Name = h.Item.Name,
            //             Description = h.Item.Description,
            //             Type = h.Item.Type,
            //             Icon = h.Item.Icon,
            //             Sprite = h.Item.Sprite,
            //             Code = h.Item.Code,
            //             RequiredLevel = h.Item.RequiredLevel,
            //             Weight = h.Item.Weight,
            //             MaxStackSize = h.Item.MaxStackSize,
            //             Rarity = h.Item.Rarity,
            //             EquipmentSlot = h.Item.EquipmentSlot,
            //             Durability = h.Item.Durability,
            //             MaxDurability = h.Item.MaxDurability,
            //             IsTradable = h.Item.IsTradable,
            //             IsUnique = h.Item.IsUnique,
            //             IsQuestItem = h.Item.IsQuestItem,
            //             VendorSellPrice = h.Item.VendorSellPrice,
            //             VendorBuyPrice = h.Item.VendorBuyPrice,
            //             IsConsumable = h.Item.IsConsumable,
            //             CooldownSeconds = h.Item.CooldownSeconds,
            //             UsageLimit = h.Item.UsageLimit,
            //             ExpirationDate = h.Item.ExpirationDate,
            //             PropertiesJson = h.Item.PropertiesJson,
            //             CreatedAt = h.Item.CreatedAt,
            //             IsActive = h.Item.IsActive
            //         } : null
            //     }).ToList(),
            //
            //     // --- GÜLLE SİSTEMİ ---
            //     ActiveCannonballType = ship.ActiveCannonballTypeId?.ToString(),
            //
            //     // --- META VERİLER ---
            //     CreatedAt = ship.CreatedAt,
            //     Victories = ship.Victories,
            //     Defeats = ship.Defeats,
            //
            //     // --- TAYFA İLİŞKİSİ ---
            //     Crew = ship.Crew.Select(c => new ShipCrewDto
            //     {
            //         Id = c.Id,
            //         Name = c.Name,
            //         Role = c.Role,
            //         ShipId = c.ShipId,
            //         Level = c.Level,
            //         Experience = c.Experience,
            //         ExperienceToNextLevel = c.ExperienceToNextLevel,
            //         CanLevelUp = c.CanLevelUp,
            //         Loyalty = c.Loyalty,
            //         Salary = c.Salary,
            //         Morale = c.Morale,
            //         Fatigue = c.Fatigue,
            //         PropertiesJson = c.PropertiesJson,
            //         HiredAt = c.HiredAt,
            //         LastWorkedAt = c.LastWorkedAt,
            //         IsActive = c.IsActive,
            //         IsOnDuty = c.IsOnDuty,
            //         IsInjured = c.IsInjured,
            //         CanWork = c.CanWork(),
            //         Efficiency = c.CalculateEfficiency(),
            //         RoleDisplayName = c.GetRoleDisplayName()
            //     }).ToList(),
            //
            //     // --- EKİPMAN İLİŞKİSİ ---
            //     Equipment = ship.Equipment.Select(e => new EquipmentSlotDto
            //     {
            //         Id = e.Id,
            //         ShipId = e.ShipId,
            //         ItemId = e.ItemId,
            //         SlotType = e.SlotType,
            //         CreatedAt = e.CreatedAt,
            //         UpdatedAt = e.UpdatedAt,
            //         Item = e.Item != null ? new ItemDto
            //         {
            //             Id = e.Item.Id,
            //             Name = e.Item.Name,
            //             Description = e.Item.Description,
            //             Type = e.Item.Type,
            //             Icon = e.Item.Icon,
            //             Sprite = e.Item.Sprite,
            //             Code = e.Item.Code,
            //             RequiredLevel = e.Item.RequiredLevel,
            //             Weight = e.Item.Weight,
            //             MaxStackSize = e.Item.MaxStackSize,
            //             Rarity = e.Item.Rarity,
            //             EquipmentSlot = e.Item.EquipmentSlot,
            //             Durability = e.Item.Durability,
            //             MaxDurability = e.Item.MaxDurability,
            //             IsTradable = e.Item.IsTradable,
            //             IsUnique = e.Item.IsUnique,
            //             IsQuestItem = e.Item.IsQuestItem,
            //             VendorSellPrice = e.Item.VendorSellPrice,
            //             VendorBuyPrice = e.Item.VendorBuyPrice,
            //             IsConsumable = e.Item.IsConsumable,
            //             CooldownSeconds = e.Item.CooldownSeconds,
            //             UsageLimit = e.Item.UsageLimit,
            //             ExpirationDate = e.Item.ExpirationDate,
            //             PropertiesJson = e.Item.PropertiesJson,
            //             CreatedAt = e.Item.CreatedAt,
            //             IsActive = e.Item.IsActive
            //         } : null
            //     }).ToList()
            // };
        }

        /// <summary>
        /// Oyuncunun oyuna giriş yapacağı aktif gemiyi ayarlar.
        /// </summary>
        public async Task<bool> SetActiveShipAsync(Guid accountId, Guid shipId)
        {
            // Önce oyuncuyu ve TÜM gemilerini tek seferde çekiyoruz.
            var player = await context.Players
                .Include(p => p.Ships)
                .FirstOrDefaultAsync(p => p.AccountId == accountId);

            if (player == null) return false; // Oyuncu bulunamadı.

            // Seçilen geminin gerçekten bu oyuncuya ait olup olmadığını kontrol et.
            var targetShip = player.Ships.FirstOrDefault(s => s.Id == shipId);
            if (targetShip == null)
            {
                return false; // Oyuncunun böyle bir gemisi yok.
            }

            // Entity'deki ilgili metodu çağırarak aktif gemiyi ayarla.
            // Bu metot, ActiveShipId'yi ve ActiveShip nesnesini günceller.
            player.SetActiveShip(targetShip.Id);

            // Tüm gemilerin IsActive durumunu da güncelleyelim.
            foreach (var ship in player.Ships)
            {
                // Sadece targetShip'in IsActive'i true, diğerlerininki false olmalı.
                // Gemi entity'nize bir `SetIsActive(bool)` metodu eklemek en temizi olur.
                // Şimdilik doğrudan property'yi set ettiğimizi varsayalım:
                // ship.IsActive = (ship.Id == shipId);
            }

            // Değişiklikleri veritabanına kaydet.
            await context.SaveChangesAsync();

            // 🚀 YENİ: Aktif gemi değiştiğinde stats'ları hesapla ve cache'le
            try
            {
                logger.LogInformation("🎯 Aktif gemi değişti, stats hesaplanıyor: PlayerId={PlayerId}, ShipId={ShipId}",
                    player.Id, shipId);

                await playerStatsService.CalculateAndCachePlayerStats(player.Id, shipId);

                logger.LogInformation("✅ Stats başarıyla cache'lendi: PlayerId={PlayerId}, ShipId={ShipId}",
                    player.Id, shipId);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Stats cache'leme hatası: PlayerId={PlayerId}, ShipId={ShipId}",
                    player.Id, shipId);
                // Stats cache'leme hatası oyun akışını bozmasın, devam et
            }

            return true;
        }

        public async Task<ShipDetailDto?> GetShipDetailsByIdAsync(Guid shipId)
        {
            // 1. Veritabanından, tüm ilişkileriyle birlikte tam Ship entity'sini çek.
            // DTO'da ihtiyaç duyacağımız tüm ilişkili tabloları .Include() ile çağırdığımızdan emin olmalıyız.
            var shipEntity = await context.Ships
                .AsNoTracking() // Sadece okuma yapacağımız için performansı artırır.
                .Include(s => s.Crew)
                .Include(s => s.Equipment)
                .ThenInclude(e => e.Item) // Ekipmanın kendi Item detaylarını da al.
                .Include(s => s.Hold)
                .ThenInclude(h => h.Item) // Ambardaki eşyaların Item detaylarını da al.
                .Include(s => s.ShipCannonballs)
                .FirstOrDefaultAsync(s => s.Id == shipId);

            if (shipEntity == null)
            {
                return null; // Gemi bulunamadı.
            }

            // 2. Entity'yi DTO'ya dönüştür (Mapping).
            var shipDetailDto = new ShipDetailDto
            {
                // Temel Gemi Bilgileri
                Id = shipEntity.Id,
                Name = shipEntity.Name,
                Level = shipEntity.Level,
                Experience = shipEntity.Experience,
                RequiredExperienceForNextLevel = shipEntity.RequiredExperienceForNextLevel,

                // Pozisyon ve Rotasyon
                PositionX = shipEntity.PositionX,
                PositionY = shipEntity.PositionY,
                PositionZ = shipEntity.PositionZ,
                RotationX = shipEntity.RotationX,
                RotationY = shipEntity.RotationY,
                RotationZ = shipEntity.RotationZ,
                RotationW = shipEntity.RotationW,

                // Can ve Vigor
                CurrentHull = shipEntity.CurrentHull,
                MaxHull = shipEntity.MaxHull,
                CurrentVigor = shipEntity.CurrentVigor,
                MaxVigor = shipEntity.MaxVigor,

                // Temel Savaş Statları
                AttackPower = shipEntity.AttackPower,
                Armor = shipEntity.Armor,
                Speed = shipEntity.Speed,
                Maneuverability = shipEntity.Maneuverability,
                Range = shipEntity.Range,
                AttackRate = shipEntity.AttackRate,
                CriticalHitChance = shipEntity.CriticalHitChance,
                CriticalHitDamage = shipEntity.CriticalHitDamage,

                // Gülle Envanteri
                ActiveCannonballCode = shipEntity.ActiveCannonballCode,
                CannonballInventory = shipEntity.ShipCannonballs.Select(inventory => new ShipCannonballInventoryDto
                {
                    CannonballCode = inventory.CannonballCode,
                    Quantity = inventory.Quantity
                }).ToList(),

                // Ambar (Hold) İçeriği
                Hold = shipEntity.Hold.Select(inventoryItem => new InventoryItemDto
                {
                    Id = inventoryItem.Id,
                    ShipId = inventoryItem.ShipId,
                    ItemId = inventoryItem.ItemId,
                    Quantity = inventoryItem.Quantity,
                    Item = new ItemDto // İç içe mapping
                    {
                        Id = inventoryItem.Item.Id,
                        Name = inventoryItem.Item.Name,
                        Description = inventoryItem.Item.Description,
                        Icon = inventoryItem.Item.Icon,
                        Weight = inventoryItem.Item.Weight,
                        MaxStackSize = inventoryItem.Item.MaxStackSize,
                        Rarity = inventoryItem.Item.Rarity,
                        Type = inventoryItem.Item.Type
                        // DTO için gerekli diğer Item özelliklerini de buraya ekleyin...
                    }
                }).ToList(),

                // Ekipman (Equipment) Slotları
                Equipment = shipEntity.Equipment.Select(slot => new EquipmentSlotDto
                {
                    Id = slot.Id,
                    SlotType = slot.SlotType,
                    Item = new ItemDto
                    {
                        Id = slot.Item.Id,
                        Name = slot.Item.Name,
                        Icon = slot.Item.Icon,
                        Rarity = slot.Item.Rarity
                        // DTO için gerekli diğer Item özelliklerini de buraya ekleyin...
                    }
                }).ToList(),

                // Tayfa (Crew) Listesi
                Crew = shipEntity.Crew.Select(crewMember => new ShipCrewDto
                {
                    Id = crewMember.Id,
                    Name = crewMember.Name,
                    Role = crewMember.Role,
                    Level = crewMember.Level
                    // DTO için gerekli diğer Crew özelliklerini de buraya ekleyin...
                }).ToList()
            };

            return shipDetailDto;
        }

   
    }
}