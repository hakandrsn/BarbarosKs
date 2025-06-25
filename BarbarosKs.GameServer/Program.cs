using System.Net.Http.Json;
using BarbarosKs.core.DTOs;
using BarbarosKs.GameServer;


var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();
builder.Services.AddHttpClient();

var host = builder.Build();
host.Run();

public class GameConnectionHandler
{
    private readonly IHttpClientFactory _httpClientFactory;

    public GameConnectionHandler(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<PlayerDto> ValidateAndGetPlayerData(string jwtToken)
    {
        var client = _httpClientFactory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", jwtToken);
        
        // WebAPI'ın adresini appsettings.json'dan almalısın
        var response = await client.GetAsync("http://localhost:5001/api/auth/me"); // "me" endpoint'i token'a göre oyuncuyu döndürür

        if (response.IsSuccessStatusCode)
        {
            var playerDto = await response.Content.ReadFromJsonAsync<PlayerDto>();
            return playerDto;
        }
        return null;
    }
}