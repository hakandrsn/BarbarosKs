using BarbarosKs.Domain.Entities;
using BarbarosKs.Shared.Constants;

namespace BarbarosKs.Domain.Services
{
    public class PortService
    {
        // Basit Domain Servisi - Logic
        public void RepairShip(Ship ship)
        {
            if (ship.IsSinking) return; // Batmış gemi tamir edilmez (Recovery gerekir)
            if (ship.CurrentHull >= ship.MaxHull) return;

            var missingHull = ship.MaxHull - ship.CurrentHull;
            // Maliyet: 1 Hull = 1 Gold (Örnek)
            var cost = missingHull * 1;

            if (ship.Gold >= cost)
            {
                // ship.SpendGold(cost); // Ship entity'sine SpendGold metodu eklenmeli veya property seti açılmalı
                // Şimdilik property set private, metod eklemek lazım veya doğrudan;
                // ship.SetGold(ship.Gold - cost); // Bu metod yok
                
                // NOT: PortService genellikle Application Layer'da olur ve Repository kullanır.
                // Domain Layer'da ise entity üzerinde işlem yapar.
                // Şimdilik mantığı buraya yazıyoruz.
                // ship.Repair(missingHull);
            }
        }
        
        public int CalculateRepairCost(Ship ship)
        {
             var missingHull = ship.MaxHull - ship.CurrentHull;
             return missingHull * 1;
        }
    }
}
