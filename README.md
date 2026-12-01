# Servis Takip

Telefon ve bilgisayar servisleri için Windows Forms iş emri takip uygulaması.

## Teknolojiler

- C# / .NET 10, Windows Forms (DevExpress arayüz kontrolleri sonradan eklenecek)
- PostgreSQL 16 (Docker), Entity Framework Core
- xUnit
- Yapay zekâ: arıza sınıflandırma (öneri üretir, insan onaylar; kapalıyken uygulama çalışır)

## Katmanlar

| Proje | Görevi |
| --- | --- |
| `ServisTakip.Domain` | Varlıklar, enum'lar, durum sınıfları, `Cihaz` kalıtımı |
| `ServisTakip.Application` | İş mantığı, arayüzler (`IRepository<T>`, `IAiService`) |
| `ServisTakip.Infrastructure` | EF Core, `DbContext`, migration'lar, AI sağlayıcısı |
| `ServisTakip.UI` | Windows Forms arayüzü |
| `ServisTakip.Tests` | Birim ve entegrasyon testleri |

## Çalıştırma

Gereksinimler: .NET SDK 10, Docker Desktop.

```powershell
# 1. Veritabanı ayarları
Copy-Item .env.example .env      # sonra .env içindeki parolayı değiştir

# 2. PostgreSQL'i başlat
docker compose up -d

# 3. Derle ve test et
dotnet build
dotnet test
```

Bağlantı dizesi `.env`'den değil, User Secrets'tan okunur (uygulama için ayrı; ayrıntı ilerleyen adımlarda eklenecek).
