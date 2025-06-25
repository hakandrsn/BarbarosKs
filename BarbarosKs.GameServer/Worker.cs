using System.Net;
using System.Net.WebSockets;
using System.Text;

namespace BarbarosKs.GameServer;

public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly HttpListener _httpListener;

        public Worker(ILogger<Worker> logger)
        {
            _logger = logger;
            _httpListener = new HttpListener();
            _httpListener.Prefixes.Add("http://localhost:8081/"); // Bu sunucunun adresi
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _httpListener.Start();
            _logger.LogInformation("Game Server http://localhost:8081/ adresinde başlatıldı.");

            while (!stoppingToken.IsCancellationRequested)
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
        }

        private async Task ProcessWebSocketRequest(HttpListenerContext context, CancellationToken stoppingToken)
        {
            try
            {
                HttpListenerWebSocketContext webSocketContext = await context.AcceptWebSocketAsync(subProtocol: null);
                WebSocket webSocket = webSocketContext.WebSocket;
                _logger.LogInformation("Yeni bir oyuncu bağlandı.");

                // TODO: Oyuncuyu bir GameInstance'a (oyun odasına) ekle.
                // İlk mesaj olarak oyuncudan WebAPI'dan aldığı JWT'yi isteyebilirsin.
                // Bu JWT'yi WebAPI'a sorarak oyuncunun kim olduğunu doğrulayabilirsin.

                var buffer = new byte[1024 * 4];
                while (webSocket.State == WebSocketState.Open && !stoppingToken.IsCancellationRequested)
                {
                    WebSocketReceiveResult result = await webSocket.ReceiveAsync(new ArraySegment<byte>(buffer), stoppingToken);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        await webSocket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Bağlantı kapatıldı.", stoppingToken);
                    }
                    else
                    {
                        // Gelen mesajı işle (oyuncu hareketi, ateş etme vb.)
                        var message = Encoding.UTF8.GetString(buffer, 0, result.Count);
                        _logger.LogInformation("Mesaj alındı: {message}", message);

                        // TODO: Gelen mesaja göre oyun dünyasını güncelle ve durumu diğer oyunculara yayınla.
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "WebSocket hatası.");
            }
            
            _logger.LogInformation("Oyuncu bağlantısı sonlandı.");
        }
    }