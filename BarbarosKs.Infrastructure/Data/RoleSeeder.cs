using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using BarbarosKs.Domain.Entities;

namespace BarbarosKs.Infrastructure.Data {
    public static class RoleSeeder {
        public static async Task SeedRolesAsync(GameDbContext context, ILogger logger) {
            try {
                logger.LogInformation("🔄 Role seed işlemi başlatılıyor...");

                var existingRoles = await context.Roles.ToListAsync();

                if (existingRoles.Count != 0) {
                    logger.LogInformation("✅ Role tipleri zaten mevcut ({Count} adet), seed atlanıyor", existingRoles.Count);
                    return;
                }

                var roles = new List<Role> {
                    new Role { Name = "Player" },
                    new Role { Name = "Manager" },
                    new Role { Name = "Support" },
                    new Role { Name = "Admin" }
                };

                await context.Roles.AddRangeAsync(roles);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Role tipleri başarıyla seed edildi ({Count} adet)", roles.Count);
            } catch (Exception ex) {
                logger.LogError(ex, "Role seed işlemi sırasında hata oluştu");
            }
        }
    }
}