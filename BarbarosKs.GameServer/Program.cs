using System.Net.Http.Json;
using BarbarosKs.core.DTOs;
using BarbarosKs.GameServer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = Host.CreateApplicationBuilder(args);

// Servis yapılandırmaları
builder.Services.AddHostedService<Worker>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<GameConnectionHandler>();

// Konfigürasyon ayarları
builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true);
builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", optional: true, reloadOnChange: true);
builder.Configuration.AddEnvironmentVariables();

var host = builder.Build();
host.Run();

public class GameConnectionHandler
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GameConnectionHandler> _logger;

    public GameConnectionHandler(IHttpClientFactory httpClientFactory, IConfiguration configuration, ILogger<GameConnectionHandler> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<AccountDto> ValidateAndGetPlayerData(string jwtToken)
    {
        try
        {
            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);

            // WebAPI'ın adresini konfigürasyondan al
            var apiUrl = _configuration.GetValue<string>("WebApi:BaseUrl") ?? "http://localhost:5001";
            var response = await client.GetAsync($"{apiUrl}/api/auth/me"); // "me" endpoint'i token'a göre oyuncuyu döndürür

            if (response.IsSuccessStatusCode)
            {
                var playerDto = await response.Content.ReadFromJsonAsync<AccountDto>();
                return playerDto;
            }

            _logger.LogWarning("Token doğrulaması başarısız. StatusCode: {StatusCode}", response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token doğrulaması sırasında hata oluştu.");
            return null;
        }
    }
}