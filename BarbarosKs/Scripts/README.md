# Barbaros Konsol Uygulaması Scripts

## Genel Bakış
Bu klasör, Barbaros Konsol Uygulaması'nın script dosyalarını içerir. Scriptler, uygulamanın çeşitli işlevlerini gerçekleştirmek için kullanılan C# sınıflarıdır.

## Klasör Yapısı
- **Core/**: Temel sistem bileşenleri
- **Characters/**: Karakter sınıfları ve özellikleri
- **Skills/**: Beceri sistemleri ve tanımları
- **Utils/**: Yardımcı sınıflar ve araçlar

## Geliştirme Kuralları
1. Her script dosyası tek bir sorumluluğa sahip olmalıdır
2. İsimlendirme kurallarına uyulmalıdır (PascalCase sınıflar için, camelCase değişkenler için)
3. Tüm genel metodlar ve sınıflar için XML belgelendirmesi yapılmalıdır
4. Performans açısından kritik kod blokları için uygun optimizasyon teknikleri kullanılmalıdır

## Kullanım
Script dosyalarını kullanmak için Program.cs dosyasından ilgili sınıfları import edin ve gerekli metodları çağırın.

```csharp
using BarbarosKs.Scripts.Core;
using BarbarosKs.Scripts.Characters;
```
