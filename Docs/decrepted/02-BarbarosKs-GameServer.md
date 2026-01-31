# BarbarosKs.GameServer - Oyun Sunucusu Projesi

## Proje Açıklaması

BarbarosKs.GameServer, BarbarosKs MMO oyunu için gerçek zamanlı oyun sunucusu hizmetleri sağlayan Worker Service projesidir. Bu proje, oyuncular arası iletişim, oyun dünyası yönetimi, ve gerçek zamanlı oyun mekaniği işlemlerini yönetir.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **Microsoft.Extensions.Hosting** - Worker Service framework'ü
- **System.Net.Sockets** - TCP/UDP socket iletişimi
- **Newtonsoft.Json** - JSON serialization
- **Microsoft.Extensions.Http** - HTTP client servisleri

## Proje Yapısı

```
BarbarosKs.GameServer/
├── Core/                    # Temel oyun sunucusu bileşenleri
├── Handlers/               # Oyun event handler'ları
├── Models/                 # Oyun sunucusu modelleri
├── World/                  # Oyun dünyası yönetimi
├── Worker.cs              # Ana worker service
├── Program.cs             # Uygulama başlangıç noktası
├── appsettings.json       # Yapılandırma dosyası
└── BarbarosKs.GameServer.csproj # Proje dosyası
```

## Önemli Bağımlılıklar

### NuGet Paketleri
- `Microsoft.Extensions.Hosting` (8.0.1) - Worker service hosting
- `Microsoft.Extensions.Http` (9.0.6) - HTTP client factory
- `Newtonsoft.Json` (13.0.3) - JSON işlemleri
- `System.Net.Sockets` (4.3.0) - Socket programlama

### Proje Referansları
- `BarbarosKs.Application` - İş mantığı katmanı
- `BarbarosKs.Domain` - Domain modelleri
- `BarbarosKs.Infrastructure` - Altyapı servisleri
- `BarbarosKs.Shared.DTOs` - Paylaşılan veri transfer objeleri

## Yapılandırma

### appsettings.json
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.Hosting.Lifetime": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "WebApi": {
    "BaseUrl": "http://localhost:5001"
  },
  "Server": {
    "Port": 8081,
    "MaxPlayers": 100,
    "TickRate": 20
  }
}
```

## Build ve Çalıştırma Komutları

### Development Ortamı

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.GameServer/BarbarosKs.GameServer.csproj

# Projeyi çalıştırmak için
dotnet run --project BarbarosKs.GameServer/BarbarosKs.GameServer.csproj

# Watch mode ile çalıştırmak için (geliştirme sırasında)
dotnet watch run --project BarbarosKs.GameServer/BarbarosKs.GameServer.csproj
```

### Production Build

```bash
# Release modunda build
dotnet build BarbarosKs.GameServer/BarbarosKs.GameServer.csproj --configuration Release

# Publish etmek için
dotnet publish BarbarosKs.GameServer/BarbarosKs.GameServer.csproj --configuration Release --output ./publish/gameserver

# Self-contained deployment için
dotnet publish BarbarosKs.GameServer/BarbarosKs.GameServer.csproj --configuration Release --runtime win-x64 --self-contained --output ./publish/gameserver-win
```

### Service Olarak Çalıştırma

#### Windows Service
```bash
# Service olarak yüklemek için
sc create "BarbarosKs GameServer" binPath="C:\path\to\BarbarosKs.GameServer.exe"

# Service'i başlatmak için
sc start "BarbarosKs GameServer"

# Service'i durdurmak için
sc stop "BarbarosKs GameServer"
```

#### Linux Systemd Service
```bash
# Service dosyası oluşturun: /etc/systemd/system/barbarosks-gameserver.service
sudo systemctl enable barbarosks-gameserver
sudo systemctl start barbarosks-gameserver
sudo systemctl status barbarosks-gameserver
```

## Oyun Sunucusu Özellikleri

### Temel Özellikler
- **Gerçek Zamanlı İletişim**: TCP socket tabanlı oyuncu iletişimi
- **Oyun Dünyası Yönetimi**: Oyun dünyasının durumunu yönetir
- **Oyuncu Oturum Yönetimi**: Bağlı oyuncuları takip eder
- **Event Handling**: Oyun olaylarını işler ve yayar
- **Tick-based Update**: Belirli aralıklarla oyun durumunu günceller

### Performans Özellikleri
- **Maksimum Oyuncu**: 100 (yapılandırılabilir)
- **Tick Rate**: 20 Hz (yapılandırılabilir)
- **Port**: 8081 (yapılandırılabilir)

## Network Protokolü

### Bağlantı Türü
- **TCP Socket**: Güvenilir veri iletimi için
- **Port**: 8081 (varsayılan)

### Mesaj Formatı
```json
{
  "Type": "MessageType",
  "PlayerId": "player-id",
  "Data": {
    // Mesaj verisi
  },
  "Timestamp": "2024-01-01T00:00:00Z"
}
```

### Desteklenen Mesaj Türleri
- `PlayerConnect` - Oyuncu bağlantısı
- `PlayerDisconnect` - Oyuncu bağlantı kesimi
- `PlayerMove` - Oyuncu hareketi
- `PlayerAction` - Oyuncu aksiyonu
- `WorldUpdate` - Dünya durumu güncellemesi

## Web API Entegrasyonu

Game Server, Web API ile HTTP üzerinden iletişim kurar:

### Endpoint'ler
- `GET /api/players/{id}` - Oyuncu bilgilerini al
- `POST /api/players/{id}/status` - Oyuncu durumunu güncelle
- `GET /api/world/state` - Dünya durumunu al

### Authentication
- Web API'den alınan JWT token'ları kullanır
- Her HTTP request'te Authorization header'ı gönderir

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Game Feature Eklerken
1. `Handlers` klasörüne yeni handler ekleyin
2. `Models` klasörüne gerekli model sınıflarını ekleyin
3. `Worker.cs` dosyasında handler'ı kaydedin
4. İlgili DTO'ları `BarbarosKs.Shared.DTOs` projesine ekleyin

### Network Protocol Değişiklikleri
1. Mesaj formatını `BarbarosKs.Shared.DTOs` projesinde güncelleyin
2. Client ve server tarafında serialization/deserialization kodunu güncelleyin
3. Backward compatibility'yi göz önünde bulundurun

### Performance Tuning
1. `appsettings.json` dosyasında `TickRate` ve `MaxPlayers` değerlerini ayarlayın
2. Memory usage'ı monitor edin
3. Network bandwidth kullanımını optimize edin

### Logging ve Monitoring
1. `ILogger` interface'ini kullanarak log ekleyin
2. Performance counter'ları implement edin
3. Health check endpoint'leri ekleyin

## Güvenlik Notları

- **Input Validation**: Tüm client input'larını validate edin
- **Rate Limiting**: Spam koruması implement edin
- **Authentication**: Web API ile güvenli iletişim kurun
- **DDoS Protection**: Bağlantı limitlerini ayarlayın

## Monitoring ve Debugging

### Log Dosyaları
- Linux/macOS: `gameserver.log`
- Windows: Event Viewer veya dosya tabanlı logging

### Performance Metrics
- Connected players count
- Messages per second
- Memory usage
- CPU usage
- Network I/O

### Debug Komutları
```bash
# Detaylı logging ile çalıştırma
dotnet run --project BarbarosKs.GameServer/BarbarosKs.GameServer.csproj --verbosity detailed

# Memory profiling
dotnet-trace collect --process-id <PID> --providers Microsoft-DotNETCore-SampleProfiler
```

## Troubleshooting

### Yaygın Hatalar
1. **Port kullanımda**: `netstat -an | grep 8081` ile port durumunu kontrol edin
2. **Web API bağlantı hatası**: Web API'nin çalıştığından emin olun
3. **Memory leak**: Long-running process'lerde memory kullanımını monitor edin
4. **High CPU usage**: Tick rate'i düşürmeyi düşünün

### Performance Sorunları
1. **Yüksek latency**: Network konfigürasyonunu kontrol edin
2. **Düşük FPS**: Tick rate'i optimize edin
3. **Memory issues**: Object pooling implement edin

## Deployment Notları

### Production Deployment
1. Release mode'da build edin
2. Environment-specific configuration'ları ayarlayın
3. Service olarak çalıştırın
4. Log rotation'ı ayarlayın
5. Monitoring ve alerting kurun

### Scaling Considerations
- Horizontal scaling için load balancer kullanın
- Database connection pooling'i optimize edin
- Redis gibi distributed cache kullanmayı düşünün
