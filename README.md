🛡️ BarbarosKs: MMO Backend API
BarbarosKs, Unity ile geliştirilen MMO oyunları için tasarlanmış; veri tutarlılığı, kimlik doğrulama ve oyun içi ekonomiyi yöneten RESTful Backend çözümüdür.

Bu proje, oyunun "gerçek zamanlı fizik" (GameServer) katmanını değil; oyunun kalıcı veri katmanını (Persistence Layer) ve iş mantığını (Business Logic) oluşturur.

🚀 Mevcut Durum: Unity Client entegrasyonuna hazır, ölçeklenebilir .NET 8 mimarisi.

🏗️ Mimari Yaklaşım (Architecture)
Proje, bağımlılıkları minimize etmek ve test edilebilirliği artırmak için Clean Architecture (Onion Architecture) prensiplerine sıkı sıkıya bağlı kalınarak geliştirilmiştir.

Katmanlar
🌐 WebAPI (Presentation): Unity istemcisinin konuştuğu REST endpoint'leri.

🧠 Application (Core): CQRS (Command Query Responsibility Segregation) pattern kullanılarak yazılan iş kuralları. Tüm akış MediatR üzerinden yönetilir.

📦 Domain (Core): Veritabanından bağımsız saf varlıklar (Entities) ve kurallar.

🔧 Infrastructure: Veritabanı erişimi (EF Core), dış servisler ve implementasyonlar.

🛠️ Teknoloji Yığını (Tech Stack)
Core: .NET 8.0

Database: PostgreSQL (Entity Framework Core ile Code-First yaklaşımı)

Pattern: CQRS & Mediator Pattern (MediatR kütüphanesi)

Auth: JWT (JSON Web Token) based Authentication

Validation: FluentValidation

Documentation: Swagger / OpenAPI

Mapper: AutoMapper

🔌 Unity Entegrasyonu Nasıl Çalışır?
Bu backend, Unity tarafındaki "Game Manager" ile şu senaryolarda konuşur:

Login/Register: Oyuncu kimlik doğrulaması ve Token alımı.

Inventory Sync: Oyun açıldığında veya eşya kazanıldığında envanterin veritabanı ile eşitlenmesi.

Economy: Market alışverişleri ve para birimi işlemlerinin güvenli (server-side) doğrulanması.

Leaderboards: Oyuncu istatistiklerinin çekilmesi.

(Not: Gerçek zamanlı pozisyon senkronizasyonu ve fizik işlemleri Unity tarafındaki Network katmanında yönetilmektedir.)

🚀 Kurulum (Getting Started)
Backend servisini yerel ortamda ayağa kaldırmak için:

1. Gereksinimler
.NET 8.0 SDK

PostgreSQL Server

2. Yapılandırma (Configuration)
BarbarosKs.WebAPI altındaki appsettings.json dosyasını kendi ortamınıza göre düzenleyin.

⚠️ Güvenlik Uyarısı: Prodüksiyon ortamında veya public repolarda ConnectionString ve Secret Key değerlerini asla açık bırakmayın. Environment Variables veya User Secrets kullanın.

JSON
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=barbarosdb;User Id=postgres;Password=YOUR_SECURE_PASSWORD;"
  },
  "JwtSettings": {
    "Secret": "YOUR_SUPER_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "BarbarosKsBackend",
    "Audience": "UnityClient"
  }
}
3. Veritabanı Migrasyonu
Terminali BarbarosKs.WebAPI dizininde açın ve veritabanını oluşturun:

Bash
dotnet ef database update
4. Başlatma
Bash
dotnet run
API, https://localhost:5001/swagger adresinde dökümantasyonuyla birlikte açılacaktır.

📂 Proje Yapısı
Bash
src/
├── BarbarosKs.Domain/          # Entities, Enums, Interfaces
├── BarbarosKs.Application/     # CQRS Handlers, DTOs, Validators
├── BarbarosKs.Infrastructure/  # EF Core Context, Repositories
└── BarbarosKs.WebAPI/          # Controllers, Middlewares
👨‍💻 Geliştirici
Hakan Dursun - Backend Architect LinkedIn | GitHub
