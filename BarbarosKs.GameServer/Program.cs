using System.Net.Http.Headers;
using System.Net.Http.Json;
using BarbarosKs.core.DTOs;
using BarbarosKs.GameServer;

var builder = Host.CreateApplicationBuilder(args);

// Servis yapılandırmaları
builder.Services.AddHostedService<Worker>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<GameConnectionHandler>();

// Konfigürasyon ayarları
builder.Configuration.AddJsonFile("appsettings.json", false, true);
builder.Configuration.AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true);
builder.Configuration.AddEnvironmentVariables();

var host = builder.Build();
host.Run();

public class GameConnectionHandler
{
    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<GameConnectionHandler> _logger;

    public GameConnectionHandler(IHttpClientFactory httpClientFactory, IConfiguration configuration,
        ILogger<GameConnectionHandler> logger)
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
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwtToken);

            // WebAPI'ın adresini konfigürasyondan al
            var apiUrl = _configuration.GetValue<string>("WebApi:BaseUrl") ?? "http://localhost:5001";
            var response =
                await client.GetAsync($"{apiUrl}/api/auth/me"); // "me" endpoint'i token'a göre oyuncuyu döndürür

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