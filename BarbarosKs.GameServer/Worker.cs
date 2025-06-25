using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BarbarosKs.core.DTOs;
using Microsoft.Extensions.Configuration;

namespace BarbarosKs.GameServer;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly HttpListener _httpListener;
    private readonly GameConnectionHandler _connectionHandler;
    private readonly IConfiguration _configuration;
    private readonly Dictionary<string, PlayerSession> _playerSessions = new Dictionary<string, PlayerSession>();

    public Worker(ILogger<Worker> logger, GameConnectionHandler connectionHandler, IConfiguration configuration)
    {
        _logger = logger;
        _connectionHandler = connectionHandler;
        _configuration = configuration;
        _httpListener = new HttpListener();

        int port = _configuration.GetValue<int>("Server:Port", 8081);
        _httpListener.Prefixes.Add($"http://localhost:{port}/"); // Konfigürasyondan port numarasını al
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _httpListener.Start();
        _logger.LogInformation("Game Server http://localhost:{Port}/ adresinde başlatıldı.", 
            _configuration.GetValue<int>("Server:Port", 8081));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Yeni bir istemci bağlantısı bekle
                HttpListenerContext listenerContext = await _httpListener.GetContextAsync();
                if (listenerContext.Request.IsWebSocketRequest)
                {
                    // Eğer bir WebSocket isteği ise, bağlantıyı işlemesi için yeni bir task başlat
                    _ = ProcessWebSocketRequest(listenerContext, stoppingToken);
                }
                else
                {
                    // Normal HTTP isteği ise reddet
                    listenerContext.Response.StatusCode = 400;
                    listenerContext.Response.Close();
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Bağlantı işleme sırasında hata oluştu.");
                // Kısa bir bekleme süresi ekleyerek sürekli hata durumunda CPU kullanımını azalt
                await Task.Delay(1000, stoppingToken);
            }
        }

        _httpListener.Stop();
        _logger.LogInformation("Game Server durduruldu.");
    }

    private async Task ProcessWebSocketRequest(HttpListenerContext context, CancellationToken stoppingToken)
    {
        WebSocket webSocket = null;
        string sessionId = Guid.NewGuid().ToString();

        try
        {
            HttpListenerWebSocketContext webSocketContext = await context.AcceptWebSocketAsync(subProtocol: null);
            webSocket = webSocketContext.WebSocket;
            _logger.LogInformation("Yeni bir WebSocket bağlantısı kuruldu. SessionId: {SessionId}", sessionId);

            // İlk önce oyuncunun kimlik doğrulamasını yap
            if (!await AuthenticatePlayer(webSocket, sessionId, stoppingToken))
            {
                _logger.LogWarning("Kimlik doğrulama başarısız. Bağlantı kapatılıyor. SessionId: {SessionId}", sessionId);
                return;
            }

            // Ana oyun döngüsü
            var buffer = new byte[1024 * 4];
            while (webSocket.State == WebSocketState.Open && !stoppingToken.IsCancellationRequested)
            {
                WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stoppingToken);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Bağlantı kapatıldı.", stoppingToken);
                    break;
                }
                else
                {
                    await ProcessGameMessage(webSocket, buffer, result.Count, sessionId, stoppingToken);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "WebSocket işleme hatası. SessionId: {SessionId}", sessionId);
        }
        finally
        {
            // Oyuncu bağlantısını temizle
            if (_playerSessions.ContainsKey(sessionId))
            {
                _logger.LogInformation("Oyuncu bağlantısı sonlandı. SessionId: {SessionId}, PlayerId: {PlayerId}", 
                    sessionId, _playerSessions[sessionId].PlayerId);
                _playerSessions.Remove(sessionId);
            }
            else
            {
                _logger.LogInformation("Kimliği doğrulanmamış bağlantı sonlandı. SessionId: {SessionId}", sessionId);
            }

            // WebSocket'i kapat
            if (webSocket != null && webSocket.State != WebSocketState.Closed)
            {
                try
                {
                    await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Bağlantı sonlandı.", CancellationToken.None);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "WebSocket kapatma hatası. SessionId: {SessionId}", sessionId);
                }
            }
        }
    }

    private async Task<bool> AuthenticatePlayer(WebSocket webSocket, string sessionId, CancellationToken stoppingToken)
    {
        try
        {
            // Kimlik doğrulama isteği gönder
            var authRequest = new { type = "auth_request" };
            await SendMessageAsync(webSocket, authRequest, stoppingToken);

            // Cevabı bekle
            var authResponse = await ReceiveMessageAsync<AuthMessage>(webSocket, stoppingToken);
            if (authResponse == null || authResponse.type != "auth" || string.IsNullOrEmpty(authResponse.token))
            {
                _logger.LogWarning("Geçersiz kimlik doğrulama mesajı. SessionId: {SessionId}", sessionId);
                return false;
            }

            // Token'ı doğrula ve oyuncu bilgilerini al
            var playerDto = await _connectionHandler.ValidateAndGetPlayerData(authResponse.token);
            if (playerDto == null)
            {
                _logger.LogWarning("Token doğrulaması başarısız. SessionId: {SessionId}", sessionId);
                await SendMessageAsync(webSocket, new { type = "auth_response", success = false, message = "Geçersiz token" }, stoppingToken);
                return false;
            }

            // Oturum bilgilerini kaydet
            _playerSessions[sessionId] = new PlayerSession
            {
                SessionId = sessionId,
                PlayerId = playerDto.Id,
                PlayerEmail = playerDto.Email,
                WebSocket = webSocket,
                LastActivity = DateTime.UtcNow
            };

            // Başarılı kimlik doğrulama yanıtı gönder
            await SendMessageAsync(webSocket, new { type = "auth_response", success = true, player = playerDto }, stoppingToken);
            _logger.LogInformation("Oyuncu kimliği doğrulandı. SessionId: {SessionId}, PlayerId: {PlayerId}", sessionId, playerDto.Id);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Kimlik doğrulama sırasında hata oluştu. SessionId: {SessionId}", sessionId);
            return false;
        }
    }

    private async Task ProcessGameMessage(WebSocket webSocket, byte[] buffer, int count, string sessionId, CancellationToken stoppingToken)
    {
        try
        {
            // Gelen mesajı işle
            var message = Encoding.UTF8.GetString(buffer, 0, count);
            _logger.LogDebug("Mesaj alındı: {Message}, SessionId: {SessionId}", message, sessionId);

            // Oyuncu oturumunu kontrol et
            if (!_playerSessions.TryGetValue(sessionId, out var playerSession))
            {
                _logger.LogWarning("Kimliği doğrulanmamış mesaj alındı. SessionId: {SessionId}", sessionId);
                return;
            }

            // Son aktivite zamanını güncelle
            playerSession.LastActivity = DateTime.UtcNow;

            // Mesajı JSON olarak parse et
            var gameMessage = JsonSerializer.Deserialize<GameMessage>(message);
            if (gameMessage == null || string.IsNullOrEmpty(gameMessage.type))
            {
                _logger.LogWarning("Geçersiz mesaj formatı. SessionId: {SessionId}", sessionId);
                return;
            }

            // Mesaj tipine göre işle
            switch (gameMessage.type)
            {
                case "ping":
                    await SendMessageAsync(webSocket, new { type = "pong", timestamp = DateTime.UtcNow }, stoppingToken);
                    break;

                case "get_ships":
                    // Burada oyuncunun gemilerini getirme işlemi yapılabilir
                    // Örnek olarak boş bir liste dönüyoruz
                    await SendMessageAsync(webSocket, new { type = "ships_list", ships = new List<object>() }, stoppingToken);
                    break;

                default:
                    _logger.LogWarning("Bilinmeyen mesaj tipi: {MessageType}, SessionId: {SessionId}", gameMessage.type, sessionId);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Mesaj işleme hatası. SessionId: {SessionId}", sessionId);
        }
    }

    private async Task SendMessageAsync<T>(WebSocket webSocket, T message, CancellationToken stoppingToken)
    {
        var json = JsonSerializer.Serialize(message);
        var buffer = Encoding.UTF8.GetBytes(json);
        await webSocket.SendAsync(new ArraySegment<byte>(buffer), WebSocketMessageType.Text, true, stoppingToken);
    }

    private async Task<T> ReceiveMessageAsync<T>(WebSocket webSocket, CancellationToken stoppingToken) where T : class
    {
        var buffer = new byte[1024 * 4];
        WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stoppingToken);

        if (result.MessageType == WebSocketMessageType.Close)
            return null;

        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
        try
        {
            return JsonSerializer.Deserialize<T>(message);
        }
        catch
        {
            return null;
        }
    }

    public override async Task StopAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Game Server durduruluyor...");

        // Tüm bağlantıları kapat
        foreach (var session in _playerSessions.Values)
        {
            try
            {
                if (session.WebSocket.State == WebSocketState.Open)
                {
                    await session.WebSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Sunucu kapatılıyor", stoppingToken);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Oturum kapatma hatası. SessionId: {SessionId}", session.SessionId);
            }
        }

        _playerSessions.Clear();
        await base.StopAsync(stoppingToken);
    }
}

public class PlayerSession
{
    public string SessionId { get; set; }
    public Guid PlayerId { get; set; }
    public string PlayerEmail { get; set; }
    public WebSocket WebSocket { get; set; }
    public DateTime LastActivity { get; set; }
}

public class AuthMessage
{
    public string type { get; set; }
    public string token { get; set; }
}

public class GameMessage
{
    public string type { get; set; }
}