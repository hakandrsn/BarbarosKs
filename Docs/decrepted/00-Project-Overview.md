# BarbarosKs MMO Game Server - Proje Genel Bakış

## Proje Hakkında

BarbarosKs, modern .NET 8.0 teknolojileri kullanılarak geliştirilmiş tam özellikli bir MMO (Massively Multiplayer Online) oyun sunucusudur. Proje, Clean Architecture prensiplerine uygun olarak tasarlanmış ve gerçek zamanlı multiplayer oyun deneyimi sunmak için optimize edilmiştir.

## Mimari Genel Bakış

### Clean Architecture Katmanları

```
┌─────────────────────────────────────────────────────────────┐
│                    Presentation Layer                        │
│  ┌─────────────────────┐  ┌─────────────────────────────────┐│
│  │   BarbarosKs.WebAPI │  │   BarbarosKs.GameServer         ││
│  │   (REST API)        │  │   (Real-time Game Server)       ││
│  └─────────────────────┘  └─────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                                │
┌─────────────────────────────────────────────────────────────┐
│                   Application Layer                         │
│  ┌─────────────────────────────────────────────────────────┐│
│  │              BarbarosKs.Application                     ││
│  │    (Use Cases, CQRS, MediatR, Validation)              ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                                │
┌─────────────────────────────────────────────────────────────┐
│                     Domain Layer                            │
│  ┌─────────────────────────────────────────────────────────┐│
│  │                BarbarosKs.Domain                        ││
│  │      (Entities, Value Objects, Domain Events)          ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                                │
┌─────────────────────────────────────────────────────────────┐
│                 Infrastructure Layer                        │
│  ┌─────────────────────────────────────────────────────────┐│
│  │             BarbarosKs.Infrastructure                   ││
│  │    (Database, External Services, Repositories)         ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
```

### Shared Components

```
┌─────────────────────────────────────────────────────────────┐
│                   Shared Components                         │
│  ┌─────────────────────────────────────────────────────────┐│
│  │            BarbarosKs.Shared.DTOs                       ││
│  │         (Data Transfer Objects)                         ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
```

## Proje Yapısı

```
BarbarosKsServer/
├── BarbarosKs/                     # Ana konsol projesi
├── BarbarosKs.WebAPI/              # REST API servisi
├── BarbarosKs.GameServer/          # Gerçek zamanlı oyun sunucusu
├── BarbarosKs.Application/         # Uygulama katmanı (Use Cases)
├── BarbarosKs.Domain/              # Domain katmanı (Business Logic)
├── BarbarosKs.Infrastructure/      # Altyapı katmanı (Data Access)
├── BarbarosKs.Shared.DTOs/         # Paylaşılan DTO'lar
├── Docs/                           # Dokümantasyon
│   ├── 00-Project-Overview.md      # Bu dosya
│   ├── 01-BarbarosKs-WebAPI.md     # Web API dokümantasyonu
│   ├── 02-BarbarosKs-GameServer.md # Game Server dokümantasyonu
│   ├── 03-BarbarosKs-Domain.md     # Domain dokümantasyonu
│   ├── 04-BarbarosKs-Application.md # Application dokümantasyonu
│   ├── 05-BarbarosKs-Infrastructure.md # Infrastructure dokümantasyonu
│   ├── 06-BarbarosKs-Shared-DTOs.md # Shared DTOs dokümantasyonu
│   └── 07-BarbarosKs-Main.md       # Ana proje dokümantasyonu
├── Scripts/                        # Build ve deployment script'leri
├── Tests/                          # Test projeleri
├── README.md                       # Proje README
└── BarbarosKs.sln                  # Solution dosyası
```

## Teknoloji Stack'i

### Backend Technologies
- **.NET 8.0** - Ana framework
- **ASP.NET Core** - Web API framework
- **Entity Framework Core** - ORM
- **PostgreSQL** - Ana veritabanı
- **MediatR** - CQRS pattern implementation
- **AutoMapper** - Object mapping
- **FluentValidation** - Input validation
- **Serilog** - Structured logging
- **JWT Bearer** - Authentication
- **BCrypt.Net** - Password hashing
- **Newtonsoft.Json** - JSON serialization

### Real-time Communication
- **TCP Sockets** - Düşük latency oyun iletişimi
- **HTTP Client** - Web API entegrasyonu
- **Custom Protocol** - Oyun mesajları için optimize edilmiş protokol

### Development Tools
- **Swagger/OpenAPI** - API dokümantasyonu
- **Docker** - Containerization
- **GitHub Actions** - CI/CD
- **SonarQube** - Code quality analysis

## Özellikler

### 🎮 Oyun Özellikleri
- **Gerçek Zamanlı Multiplayer** - Düşük latency ile eş zamanlı oyun
- **Player Management** - Oyuncu hesapları ve karakterler
- **Ship System** - Gemi yönetimi ve özelleştirme
- **Battle System** - PvP savaş sistemi
- **Guild System** - Oyuncu toplulukları
- **Quest System** - Görev sistemi
- **Trade System** - Oyuncular arası ticaret
- **Map System** - Oyun dünyası haritası

### 🔐 Güvenlik Özellikleri
- **JWT Authentication** - Token-based kimlik doğrulama
- **Role-based Authorization** - Rol tabanlı yetkilendirme
- **Password Hashing** - BCrypt ile güvenli şifre saklama
- **Input Validation** - Comprehensive input validation
- **Rate Limiting** - API rate limiting
- **CORS Support** - Cross-origin resource sharing

### 📊 Monitoring ve Logging
- **Structured Logging** - Serilog ile yapılandırılmış loglama
- **Performance Metrics** - Performans metrikleri
- **Health Checks** - Sistem sağlık kontrolleri
- **Error Tracking** - Hata takibi ve raporlama

### 🚀 Scalability
- **Microservices Ready** - Mikroservis mimarisine uygun
- **Database Sharding** - Veritabanı bölümleme desteği
- **Caching Strategy** - Redis cache entegrasyonu
- **Load Balancing** - Yük dengeleme desteği

## Hızlı Başlangıç

### Gereksinimler
- .NET 8.0 SDK
- PostgreSQL 13+
- Visual Studio 2022 veya VS Code
- Git

### Kurulum

1. **Repository'yi klonlayın**
   ```bash
   git clone <repository-url>
   cd BarbarosKsServer
   ```

2. **Veritabanını kurun**
   ```bash
   # PostgreSQL'de veritabanı oluşturun
   createdb barbaros
   
   # Migration'ları çalıştırın
   dotnet ef database update --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI
   ```

3. **Configuration'ı ayarlayın**
   ```bash
   # appsettings.json dosyalarını düzenleyin
   # Connection string'leri ve JWT secret'larını güncelleyin
   ```

4. **Projeleri çalıştırın**
   ```bash
   # Web API'yi başlatın
   dotnet run --project BarbarosKs.WebAPI
   
   # Game Server'ı başlatın (yeni terminal)
   dotnet run --project BarbarosKs.GameServer
   ```

### Test Etme

```bash
# Unit testleri çalıştırın
dotnet test

# API'yi test edin
curl -X GET https://localhost:7001/api/health

# Swagger UI'ya erişin
# https://localhost:7001/swagger
```

## Development Workflow

### 1. Feature Development
```bash
# Feature branch oluşturun
git checkout -b feature/new-feature

# Değişiklikleri yapın
# Tests yazın
# Commit edin
git commit -m "feat: add new feature"

# Push edin
git push origin feature/new-feature

# Pull request oluşturun
```

### 2. Database Changes
```bash
# Migration oluşturun
dotnet ef migrations add MigrationName --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ı uygulayın
dotnet ef database update --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI

# Migration'ı geri alın (gerekirse)
dotnet ef database update PreviousMigrationName --project BarbarosKs.Infrastructure --startup-project BarbarosKs.WebAPI
```

### 3. Testing Strategy
```bash
# Unit tests
dotnet test Tests/BarbarosKs.Domain.Tests/

# Integration tests
dotnet test Tests/BarbarosKs.Integration.Tests/

# Load tests
dotnet test Tests/BarbarosKs.LoadTests/
```

## Deployment

### Docker Deployment
```bash
# Docker image'ları build edin
docker build -t barbarosks-webapi -f BarbarosKs.WebAPI/Dockerfile .
docker build -t barbarosks-gameserver -f BarbarosKs.GameServer/Dockerfile .

# Container'ları çalıştırın
docker-compose up -d
```

### Production Deployment
```bash
# Production build
dotnet publish BarbarosKs.WebAPI -c Release -o ./publish/webapi
dotnet publish BarbarosKs.GameServer -c Release -o ./publish/gameserver

# Service olarak çalıştırın
sudo systemctl start barbarosks-webapi
sudo systemctl start barbarosks-gameserver
```

## Monitoring ve Maintenance

### Log Locations
- **WebAPI Logs**: `/var/log/barbarosks/webapi/`
- **GameServer Logs**: `/var/log/barbarosks/gameserver/`
- **Database Logs**: PostgreSQL log directory

### Health Checks
- **WebAPI Health**: `GET /health`
- **GameServer Health**: TCP connection test
- **Database Health**: Connection pool status

### Performance Monitoring
- **Application Metrics**: Custom metrics via Serilog
- **Database Performance**: PostgreSQL performance insights
- **Network Metrics**: TCP connection statistics

## Troubleshooting

### Common Issues

1. **Database Connection Issues**
   ```bash
   # Connection string'i kontrol edin
   # PostgreSQL servisinin çalıştığından emin olun
   sudo systemctl status postgresql
   ```

2. **Port Conflicts**
   ```bash
   # Port'ların kullanımda olup olmadığını kontrol edin
   netstat -tulpn | grep :7001
   netstat -tulpn | grep :8080
   ```

3. **Memory Issues**
   ```bash
   # Memory kullanımını kontrol edin
   free -h
   # GC settings'leri ayarlayın
   ```

### Debug Mode
```bash
# Debug modunda çalıştırın
export ASPNETCORE_ENVIRONMENT=Development
dotnet run --project BarbarosKs.WebAPI

# Verbose logging aktif edin
export Serilog__MinimumLevel=Debug
```

## Contributing

### Code Style
- C# coding conventions'larını takip edin
- XML documentation yazın public API'ler için
- Unit test coverage %80'in üzerinde tutun

### Pull Request Process
1. Feature branch oluşturun
2. Tests yazın
3. Documentation güncelleyin
4. Code review sürecini takip edin
5. CI/CD pipeline'ının geçtiğinden emin olun

### Issue Reporting
- Bug report template'ini kullanın
- Reproduction steps ekleyin
- Environment bilgilerini paylaşın
- Log dosyalarını ekleyin

## Roadmap

### v1.1 (Q2 2024)
- [ ] Redis cache entegrasyonu
- [ ] Advanced battle mechanics
- [ ] Guild wars system
- [ ] Mobile API optimization

### v1.2 (Q3 2024)
- [ ] Microservices migration
- [ ] Kubernetes deployment
- [ ] Advanced analytics
- [ ] AI-powered NPCs

### v2.0 (Q4 2024)
- [ ] Cross-platform client support
- [ ] Blockchain integration
- [ ] Advanced economy system
- [ ] Real-time voice chat

## Support

### Documentation
- [Web API Documentation](01-BarbarosKs-WebAPI.md)
- [Game Server Documentation](02-BarbarosKs-GameServer.md)
- [Domain Documentation](03-BarbarosKs-Domain.md)
- [Application Documentation](04-BarbarosKs-Application.md)
- [Infrastructure Documentation](05-BarbarosKs-Infrastructure.md)
- [Shared DTOs Documentation](06-BarbarosKs-Shared-DTOs.md)

### Contact
- **Email**: support@barbarosks.com
- **Discord**: BarbarosKs Community
- **GitHub Issues**: Repository issues section

## License

Bu proje MIT lisansı altında lisanslanmıştır. Detaylar için LICENSE dosyasına bakınız.

---

**Not**: Bu dokümantasyon sürekli güncellenmektedir. En güncel bilgiler için repository'deki dokümantasyon dosyalarını kontrol ediniz.
