# BarbarosKs.WebAPI - Web API Projesi

## Proje Açıklaması

BarbarosKs.WebAPI, BarbarosKs MMO oyunu için RESTful API servisleri sağlayan web API projesidir. Bu proje, kullanıcı kimlik doğrulama, oyuncu yönetimi ve oyun verilerinin depolanması için gerekli endpoint'leri içerir.

## Teknoloji Stack'i

- **.NET 8.0** - Ana framework
- **ASP.NET Core Web API** - Web API framework'ü
- **Entity Framework Core** - ORM (Object-Relational Mapping)
- **PostgreSQL** - Veritabanı
- **JWT (JSON Web Token)** - Kimlik doğrulama
- **BCrypt.Net** - Şifre hashleme
- **Swagger/OpenAPI** - API dokümantasyonu

## Proje Yapısı

```
BarbarosKs.WebAPI/
├── Controllers/
│   ├── AuthController.cs      # Kimlik doğrulama endpoint'leri
│   ├── PlayersController.cs   # Oyuncu yönetimi endpoint'leri
│   └── ShipController.cs      # Gemi yönetimi endpoint'leri
├── Middleware/               # Özel middleware'ler
├── Program.cs               # Uygulama başlangıç noktası
├── appsettings.json        # Yapılandırma dosyası
└── BarbarosKs.WebAPI.csproj # Proje dosyası
```

## Önemli Bağımlılıklar

### NuGet Paketleri
- `BCrypt.Net-Next` (4.0.3) - Şifre hashleme
- `Microsoft.AspNetCore.Authentication.JwtBearer` (8.0.17) - JWT kimlik doğrulama
- `Microsoft.EntityFrameworkCore.Design` (9.0.6) - EF Core tasarım araçları
- `Swashbuckle.AspNetCore` (6.6.2) - Swagger UI
- `System.IdentityModel.Tokens.Jwt` (8.12.1) - JWT token işlemleri

### Proje Referansları
- `BarbarosKs.Infrastructure` - Veritabanı ve altyapı servisleri
- `BarbarosKs.Shared.DTOs` - Paylaşılan veri transfer objeleri

## Yapılandırma

### appsettings.json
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

## Build ve Çalıştırma Komutları

### Development Ortamı

```bash
# Projeyi build etmek için
dotnet build BarbarosKs.WebAPI/BarbarosKs.WebAPI.csproj

# Projeyi çalıştırmak için
dotnet run --project BarbarosKs.WebAPI/BarbarosKs.WebAPI.csproj

# Watch mode ile çalıştırmak için (geliştirme sırasında)
dotnet watch run --project BarbarosKs.WebAPI/BarbarosKs.WebAPI.csproj
```

### Production Build

```bash
# Release modunda build
dotnet build BarbarosKs.WebAPI/BarbarosKs.WebAPI.csproj --configuration Release

# Publish etmek için
dotnet publish BarbarosKs.WebAPI/BarbarosKs.WebAPI.csproj --configuration Release --output ./publish/webapi
```

### Database Migration Komutları

```bash
# Migration oluşturmak için
dotnet ef migrations add MigrationName --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Database'i güncellemek için
dotnet ef database update --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ları listelemek için
dotnet ef migrations list --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI
```

## API Endpoint'leri

### Authentication Endpoints
- `POST /api/auth/register` - Yeni kullanıcı kaydı
- `POST /api/auth/login` - Kullanıcı girişi
- `POST /api/auth/refresh` - Token yenileme

### Player Management Endpoints
- `GET /api/players` - Tüm oyuncuları listele
- `GET /api/players/{id}` - Belirli oyuncuyu getir
- `POST /api/players` - Yeni oyuncu oluştur
- `PUT /api/players/{id}` - Oyuncu bilgilerini güncelle
- `DELETE /api/players/{id}` - Oyuncu sil

### Ship Management Endpoints
- `GET /api/ships` - Gemileri listele
- `POST /api/ships` - Yeni gemi oluştur

## Erişim Noktaları

- **HTTP**: http://localhost:5000
- **HTTPS**: https://localhost:5001
- **Swagger UI**: http://localhost:5000/swagger

## Gereksinimler

### Sistem Gereksinimleri
- .NET 8.0 SDK
- PostgreSQL 12+

### Veritabanı Kurulumu
1. PostgreSQL'i yükleyin
2. `barbaros` adında bir veritabanı oluşturun
3. Connection string'i `appsettings.json` dosyasında güncelleyin
4. Migration'ları çalıştırın

## Değişiklik Yaparken Dikkat Edilecekler

### Yeni Controller Eklerken
1. `Controllers` klasörüne yeni controller dosyasını ekleyin
2. Gerekli DTO'ları `BarbarosKs.Shared.DTOs` projesine ekleyin
3. Business logic'i `BarbarosKs.Application` projesine ekleyin
4. Repository pattern'i `BarbarosKs.Infrastructure` projesinde implement edin

### Veritabanı Değişiklikleri
1. Entity'leri `BarbarosKs.Domain` projesinde güncelleyin
2. DbContext'i `BarbarosKs.Infrastructure` projesinde güncelleyin
3. Migration oluşturun ve çalıştırın

### Yapılandırma Değişiklikleri
1. `appsettings.json` dosyasını güncelleyin
2. `Program.cs` dosyasında gerekli servisleri kaydedin
3. Environment-specific ayarları `appsettings.Development.json` dosyasında yapın

## Güvenlik Notları

- JWT secret key'i production ortamında mutlaka değiştirin
- Database connection string'ini güvenli bir şekilde saklayın
- HTTPS kullanımını production ortamında zorunlu kılın
- API rate limiting implementasyonu düşünün

## Troubleshooting

### Yaygın Hatalar
1. **Port çakışması**: appsettings.json'da port numaralarını değiştirin
2. **Database bağlantı hatası**: PostgreSQL servisinin çalıştığından emin olun
3. **Migration hataları**: Database'in var olduğundan ve erişim izinlerinin doğru olduğundan emin olun

### Log Dosyaları
- Development ortamında console'da görüntülenir
- Production ortamında log provider yapılandırması gerekir
