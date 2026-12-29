# İnşaat Malzemeleri Stok Takip Otomasyonu (kod adı: YapiStok)

Nesne Tabanlı Programlama dersi dönem projesi (bireysel). Sunum: 30.12.2026.
Dükkânın gerçek programı AYRI bir projedir; bu depo yalnızca okul projesidir ve gerçek dükkân verisi içermez.

## Föyün zorunlu şartları
- Visual Studio 2026, C#, Windows Forms, DevExpress (GridControl, form kontrolleri, rapor araçları)
- Access hariç veritabanı → SQLite + Entity Framework Core
- GitHub: süreç içinde anlamlı commit'ler, README; parola / API anahtarı / bağlantı dizesi depoya girmez
- Yapay zekâ → ML.NET ile satış tahmini
- OOP: kapsülleme, kalıtım, çok biçimlilik, interface/abstract, koleksiyon ve generic, try/catch, katmanlı yapı
- Teslim: GitHub deposu + yazılı rapor (8 başlık) + canlı demo. Raporda yapay zekâ kullanımı belirtilir.

## Katmanlar
| Proje | Görev | Bağımlı olduğu |
|---|---|---|
| YapiStok.Core | Varlıklar, iş kuralları, arayüzler, hatalar | — |
| YapiStok.Data | EF Core, SQLite, repository, iş birimi | Core |
| YapiStok.Business | Servisler, ML.NET tahmini | Core |
| YapiStok.UI | DevExpress WinForms ekranları | hepsi |
| YapiStok.Tests | xUnit testleri | Core, Data, Business |

## Kurallar
- Stok elle yazılmaz; `StokHareketi` toplamından hesaplanır. Stok eksiye düşmez.
- Hiçbir kayıt silinmez: kartlar pasife alınır; satış, mal girişi ve tahsilat ters kayıtla iptal edilir (kim, ne zaman, neden).
- Mal girişi iptalinde ortalama maliyet hareketlerden yeniden hesaplanır. Satılmış mal yüzünden stok eksiye düşecekse iptal edilmez.
- Tahsilat borçtan fazla olamaz. Hesabı kapanmamış müşteri pasife alınamaz.
- Satış fiyatı sıfırdan büyük olmalı.
- Bölünmeyen ürün (torba, adet, kova) küsuratlı alınmaz, satılmaz, sayılmaz.
- Ana birim ürün oluşturulurken verilir, sonradan değişmez.
- Hazır kategoriler ilk kurulumda gelir: Seramik, PVC Ürünleri, Boya, Kalekim, Derz Dolgu. Ölçü (60x60) kategori değildir, ürünün adına yazılır.
- Satış satırı o anki ürün adını, fiyatı ve maliyeti kopyalar.
- Satış, stok çıkışı ve müşteri borcu tek transaction içinde yazılır.
- Veresiye yalnızca izinli müşteriye, risk limitine kadar.
- Para `decimal`; yuvarlama satır bazında kuruşa, `MidpointRounding.AwayFromZero`.
- Formlarda iş kuralı yazılmaz. Formlar servisleri çağırır, `IsKuraliHatasi` mesajını gösterir.
- Maliyet ve kâr yalnızca Patron rolüne gider (servis katmanında boş bırakılır).
- Kod ve açıklamalar Türkçe, tanımlayıcılarda Türkçe karakter yok. Sadelik önceliklidir: öğrenci her sınıfı anlatabilmeli.
- Gerçek kişilere ait veri kullanılmaz; örnek veriler uydurmadır. Bu, README'de ve raporda yazılır; ekranda uyarı gösterilmez.
- Örnek veri mantıklı olmalı: güncel fiyat, işe göre sepet, üç ayda bir zam, pazar ve resmî tatilde satış yok, bugünden sonrasına kayıt yok.

## Test senaryoları
1. 20 ton Ø12 demir girişi → stok 20.000 kg, 20 ton, 1.875 boy
2. 20 m² seramik istenir (kutu 1,44 m²) → 14 kutu satılır
3. Veresiye satış → stok azalır, müşteri borcu satış tutarı kadar artar
4. Stoktan fazla satış → hata, hiçbir kayıt yazılmaz
5. Satış iptali → fiş durur, ters kayıtla stok ve borç geri döner, kim/neden yazılır
6. Sayımda 3 torba eksik → fark nedeniyle kaydedilir
7. Fiyat değişince eski satışların tutarı değişmez
8. Satış elemanı maliyet ve kâr göremez
9. Silinen (pasif) ürün listede çıkmaz, geçmiş satışta durur
10. ML.NET tahmini son 30 günlük geri testten geçirilir
11. Yanlış mal girişi iptal edilir → kayıt durur, stok ve ortalama maliyet doğru değere döner
12. Yanlış tahsilat iptal edilir → borç eski haline döner
13. 1,5 torba çimento istenir → hata; 1,5 m³ kum satılır

## Komutlar
- Derle: `dotnet build YapiStok.slnx`
- Test: `dotnet test tests/YapiStok.Tests`
- Yeni migration: `dotnet ef migrations add <Ad> --project src/YapiStok.Data`
