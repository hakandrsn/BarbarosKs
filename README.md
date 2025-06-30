# BarbarosKs MMO Game Server

**Modern .NET 8.0 ile geliştirilmiş tam özellikli MMO oyun sunucusu**

BarbarosKs, Clean Architecture prensiplerine uygun olarak tasarlanmış, gerçek zamanlı multiplayer oyun deneyimi sunan kapsamlı bir MMO sunucu çözümüdür.

## 📚 Dokümantasyon

### Proje Dokümantasyonu
- [📋 Proje Genel Bakış](Docs/00-Project-Overview.md) - Mimari ve genel bilgiler
- [🌐 Web API Dokümantasyonu](Docs/01-BarbarosKs-WebAPI.md) - REST API servisi
- [🎮 Game Server Dokümantasyonu](Docs/02-BarbarosKs-GameServer.md) - Gerçek zamanlı oyun sunucusu
- [🏗️ Domain Dokümantasyonu](Docs/03-BarbarosKs-Domain.md) - Business logic katmanı
- [⚙️ Application Dokümantasyonu](Docs/04-BarbarosKs-Application.md) - Use cases ve CQRS
- [🔧 Infrastructure Dokümantasyonu](Docs/05-BarbarosKs-Infrastructure.md) - Data access katmanı
- [📦 Shared DTOs Dokümantasyonu](Docs/06-BarbarosKs-Shared-DTOs.md) - Paylaşılan veri modelleri
- [🖥️ Ana Proje Dokümantasyonu](Docs/07-BarbarosKs-Main.md) - Konsol uygulaması

### Hızlı Başlangıç Kılavuzu

Bu kılavuz, BarbarosKs MMO projesini tek bir komut noktasından yönetmek için hazırlanmıştır. Proje, bir Game Server ve Web API bileşenlerinden oluşmaktadır.

## Kurulum Gereksinimleri

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL](https://www.postgresql.org/download/) (WebAPI veritabanı için)

## Hızlı Başlangıç

### Windows İçin

Projeyi başlatmak için PowerShell veya Command Prompt kullanabilirsiniz:

```powershell
# Tüm servisleri başlatmak için
.\BarbarosKsManager.ps1 start

# Durumu kontrol etmek için
.\BarbarosKsManager.ps1 status

# Tüm servisleri durdurmak için
.\BarbarosKsManager.ps1 stop
```

### Linux/macOS İçin

```bash
# Script'i çalıştırılabilir yapmak
chmod +x ./BarbarosKsManager.sh

# Tüm servisleri başlatmak için
./BarbarosKsManager.sh start

# Durumu kontrol etmek için
./BarbarosKsManager.sh status

# Tüm servisleri durdurmak için
./BarbarosKsManager.sh stop
```

## Detaylı Kullanım

### Windows PowerShell

```powershell
# Syntax
.\BarbarosKsManager.ps1 [Command] [Service] [-NoBrowser]

# Sadece Game Server'ı başlatmak için
.\BarbarosKsManager.ps1 start gameserver

# Sadece Web API'yi başlatmak için
.\BarbarosKsManager.ps1 start webapi

# Tarayıcı açılmadan başlatmak için
.\BarbarosKsManager.ps1 start -NoBrowser

# Yeniden başlatmak için
.\BarbarosKsManager.ps1 restart
```

### Linux/macOS Bash

```bash
# Syntax
./BarbarosKsManager.sh [Command] [Service] [nobrowser]

# Sadece Game Server'ı başlatmak için
./BarbarosKsManager.sh start gameserver

# Sadece Web API'yi başlatmak için
./BarbarosKsManager.sh start webapi

# Tarayıcı açılmadan başlatmak için
./BarbarosKsManager.sh start all nobrowser

# Yeniden başlatmak için
./BarbarosKsManager.sh restart
```

## Komutlar

- `start`: Servisleri başlatır
- `stop`: Servisleri durdurur
- `restart`: Servisleri yeniden başlatır
- `status`: Servislerin çalışma durumunu gösterir

## Servis Parametreleri

- `all`: Hem Game Server hem de Web API (varsayılan)
- `gameserver`: Sadece Game Server
- `webapi`: Sadece Web API

## Yapılandırma

### Web API Yapılandırması

Web API ayarları `BarbarosKs.WebAPI/appsettings.json` dosyasında bulunmaktadır:

```json
{
  "AllowedHosts": "*",
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=barbaros;Username=postgres;Password=barbarosks"
  },
  "Urls": "https://localhost:5001;http://localhost:5000",
  "Jwt": {
    "Key": "N7yCpESgqvxc6h9DrWe8VLbw2jG3fJKB4QZTmRsH5nUzAtPaY",
    "Issuer": "barbarosks-api",
    "Audience": "barbarosks-client",
    "ExpiryInDays": 7
  }
}
```

### Game Server Yapılandırması

Game Server ayarları `BarbarosKs.GameServer/appsettings.json` dosyasında bulunmaktadır:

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

## Erişim Noktaları

- Web API Swagger Arayüzü: http://localhost:5000/swagger
- Game Server Port: 8081

## Log Dosyaları

Linux/macOS'ta çalıştırdığınızda, log dosyaları şu konumlarda oluşturulur:

- Web API Logs: `BarbarosKs.WebAPI/webapi.log`
- Game Server Logs: `BarbarosKs.GameServer/gameserver.log`

## Hata Giderme

1. **Port Çakışması**: Eğer belirtilen portlar başka uygulamalar tarafından kullanılıyorsa, ilgili appsettings.json dosyalarında portları değiştirin.

2. **Veritabanı Bağlantısı**: PostgreSQL'in çalıştığından ve veritabanının oluşturulduğundan emin olun.

3. **Süreç Hala Çalışıyor**: Eğer bir hata nedeniyle süreçler düzgün kapatılmadıysa:

   Windows için:
   ```powershell
   Get-Process -Name dotnet | Where-Object { $_.CommandLine -like "*BarbarosKs*" } | Stop-Process -Force
   ```

   Linux/macOS için:
   ```bash
   pkill -f "dotnet.*BarbarosKs"
   ```

## Geliştirme

Projenin farklı bileşenlerini anlamak için solution yapısı:

- **BarbarosKs.WebAPI**: Kullanıcı yönetimi, veri depolama ve oyun sunucusu ile etkileşim için RESTful API sağlar.
- **BarbarosKs.GameServer**: MMO oyun sunucusu, gerçek zamanlı oyun mantığını ve oyuncu iletişimini yönetir.
- **BarbarosKs.Domain**: İş modelleri ve temel varlıklar.
- **BarbarosKs.Application**: İş mantığı ve servis katmanı.
- **BarbarosKs.Infrastructure**: Veritabanı erişimi ve harici servis entegrasyonları.

## Lisans

Tüm hakları saklıdır © BarbarosKs MMO Projesi