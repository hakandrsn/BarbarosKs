using BarbarosKs.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BarbarosKs.Infrastructure.Data
{
    /// <summary>
    /// Server verilerini seed eder - development ve production server'ları
    /// </summary>
    public static class ServerSeeder
    {
        public static async Task SeedAsync(GameDbContext context, ILogger logger)
        {
            try
            {
                logger.LogInformation("🖥️ Starting Server seeding...");

                // Check if servers already exist
                if (await context.Servers.AnyAsync())
                {
                    logger.LogInformation("✅ Servers already exist, skipping seeding");
                    return;
                }

                var servers = new List<Server>
                {
                    // Development localhost server
                    new Server(
                        name: "DEV_LOCALHOST_01",
                        hostName: "localhost", 
                        port: 7777,
                        maxPlayers: 100,
                        region: "LOCAL"
                    ),
                    
                    // Additional development server
                    new Server(
                        name: "DEV_LOCALHOST_02",
                        hostName: "127.0.0.1", 
                        port: 7778,
                        maxPlayers: 50,
                        region: "LOCAL"
                    ),
                    
                    // Test production-like server
                    new Server(
                        name: "TEST_SERVER_01",
                        hostName: "localhost", 
                        port: 8888,
                        maxPlayers: 200,
                        region: "EU"
                    )
                };

                await context.Servers.AddRangeAsync(servers);
                await context.SaveChangesAsync();

                logger.LogInformation("✅ Successfully seeded {ServerCount} servers", servers.Count);

                // Log each server
                foreach (var server in servers)
                {
                    logger.LogInformation("🖥️ Seeded Server: {Name} ({HostName}:{Port}) - Max: {MaxPlayers} players", 
                        server.Name, server.HostName, server.Port, server.MaxPlayers);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Error seeding servers");
                throw;
            }
        }

        /// <summary>
        /// Update existing servers or add new ones for production
        /// </summary>
        public static async Task SeedProductionServersAsync(GameDbContext context, ILogger logger)
        {
            try
            {
                logger.LogInformation("🚀 Starting Production Server seeding...");

                var productionServers = new List<(string name, string hostName, int port, int maxPlayers, string region)>
                {
                    ("PROD_EU_01", "game-eu-01.barbarosks.com", 7777, 500, "EU"),
                    ("PROD_EU_02", "game-eu-02.barbarosks.com", 7777, 500, "EU"),
                    ("PROD_US_01", "game-us-01.barbarosks.com", 7777, 500, "US"),
                    ("PROD_AS_01", "game-as-01.barbarosks.com", 7777, 500, "AS")
                };

                foreach (var (name, hostName, port, maxPlayers, region) in productionServers)
                {
                    var existingServer = await context.Servers.FirstOrDefaultAsync(s => s.Name == name);
                    
                    if (existingServer == null)
                    {
                        var newServer = new Server(name, hostName, port, maxPlayers, region);
                        await context.Servers.AddAsync(newServer);
                        logger.LogInformation("🆕 Added production server: {Name}", name);
                    }
                    else
                    {
                        logger.LogInformation("✅ Production server already exists: {Name}", name);
                    }
                }

                await context.SaveChangesAsync();
                logger.LogInformation("🚀 Production servers seeding completed");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Error seeding production servers");
                throw;
            }
        }

        /// <summary>
        /// Reset all servers to healthy state (for development)
        /// </summary>
        public static async Task ResetServersAsync(GameDbContext context, ILogger logger)
        {
            try
            {
                logger.LogInformation("🔄 Resetting all servers to healthy state...");

                var servers = await context.Servers.ToListAsync();
                
                foreach (var server in servers)
                {
                    server.SetActive(true);
                    server.UpdateHeartbeat(true);
                    server.UpdatePlayerCount(0); // Reset player count
                }

                await context.SaveChangesAsync();
                
                logger.LogInformation("✅ Reset {ServerCount} servers", servers.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Error resetting servers");
                throw;
            }
        }

        /// <summary>
        /// Simulate server heartbeats for testing
        /// </summary>
        public static async Task SimulateHeartbeatsAsync(GameDbContext context, ILogger logger)
        {
            try
            {
                var servers = await context.Servers.Where(s => s.IsActive).ToListAsync();
                var random = new Random();

                foreach (var server in servers)
                {
                    // Simulate realistic player counts
                    var playerCount = server.Name.Contains("DEV") 
                        ? random.Next(0, 10)  // Dev servers: 0-10 players
                        : random.Next(50, (int)(server.MaxPlayers * 0.8)); // Prod: 50-80% capacity

                    server.UpdatePlayerCount(playerCount);
                    server.UpdateHeartbeat(true);
                }

                await context.SaveChangesAsync();
                
                logger.LogInformation("📊 Updated heartbeats for {ServerCount} servers", servers.Count);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "❌ Error simulating heartbeats");
                throw;
            }
        }
    }
}