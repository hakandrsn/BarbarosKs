using BarbarosKs.Application.Interfaces;
using BarbarosKs.Domain.Entities;
using BarbarosKs.Infrastructure.Data;
using BarbarosKs.Shared.DTOs;
using BarbarosKs.Shared.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BarbarosKs.Shared.V2Enums;

namespace BarbarosKs.Infrastructure.Services;

public class SyncService(
    GameDbContext context,
    ILogger<SyncService> logger) : ISyncService
{
    public async Task<int> ProcessBatchSyncAsync(BatchSyncRequestDto request)
    {
        if (request.Updates == null || request.Updates.Count == 0)
            return 0;

        int processedCount = 0;

        // Transaction başlatıyoruz ki tüm batch güvenli bir şekilde işlensin
        using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            foreach (var update in request.Updates)
            {
                try
                {
                    // 1. Ship Stats Update (Hull, Vigor, Exp, Level)
                    // Player entity'sinde Exp/Level yok, Ship entity'sinde var.
                    var ship = await context.Ships.FindAsync(update.ShipId);
                    if (ship != null && ship.PlayerId == update.PlayerId)
                    {
                        // Yeni eklediğimiz metodu kullanıyoruz
                        // Reflection ile private set property'leri güncelle (Ship.cs'ye dokunmamak için)
                        typeof(Ship).GetProperty("CurrentHull")?.SetValue(ship, update.CurrentHull);
                        typeof(Ship).GetProperty("CurrentVigor")?.SetValue(ship, update.CurrentVigor);
                        typeof(Ship).GetProperty("Experience")?.SetValue(ship, update.CurrentExp);
                        typeof(Ship).GetProperty("Level")?.SetValue(ship, update.CurrentLevel);
                        typeof(Ship).GetProperty("UpdatedAt")?.SetValue(ship, DateTime.UtcNow);
                    }

                    // 2. Ammo Usage Update
                    if (update.AmmoUsage != null && update.AmmoUsage.Count > 0)
                    {
                        foreach (var ammo in update.AmmoUsage)
                        {
                            var cannonballCode = ammo.Key;
                            var quantityUsed = ammo.Value;

                            // Stoktan düş (Unified Inventory)
                            var shipAmmo = await context.InventoryItems
                                .FirstOrDefaultAsync(sc => sc.ShipId == update.ShipId && sc.ItemCode == cannonballCode && sc.Location == ItemLocation.AmmoSlot);

                            if (shipAmmo != null)
                            {
                                var newQuantity = Math.Max(0, shipAmmo.Quantity - quantityUsed);
                                shipAmmo.SetQuantity(newQuantity);
                            }
                        }
                    }

                    processedCount++;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Error processing sync for Player {PlayerId}", update.PlayerId);
                    // Tek bir oyuncudaki hata tüm batch'i patlatmasın diye burada yutabiliriz
                    // veya transaction olduğu için throw edip hepsini geri alabiliriz.
                    // Lazy sync mantığında genelde "best effort" çalışılır, o yüzden loglayıp devam ediyoruz.
                }
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            logger.LogInformation("Batch sync completed. Processed {Count} updates.", processedCount);
            return processedCount;
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            logger.LogError(ex, "Fatal error in batch sync transaction");
            throw;
        }
    }
}
