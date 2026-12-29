# İnşaat Malzemeleri Stok Takip Otomasyonu

İnşaat malzemesi satan bir işletme için **stok, satış ve veresiye takip** programı. Koddaki kısa adı **YapiStok**.
Nesne Tabanlı Programlama dersi dönem projesi (Windows Forms + DevExpress).

![Ana ekran](docs/ekranlar/ana-ekran.png)

> Ekran görüntülerindeki ürün, müşteri ve satışlar **örnek veridir**; gerçek bir işletmeye ait değildir.

## Neler yapar?

- **Ürün ve stok:** Seramik kutu/m², yapıştırıcı torba/palet, PVC süpürgelik boy/paket, demir kg/ton/boy olarak satılır; program birimler arasında kendisi çevirir.
- **Kategoriler:** Seramik, PVC Ürünleri, Boya, Kalekim ve Derz Dolgu hazır gelir; yenisi eklenebilir.
- **Stok hareketleri:** Mal girişi, fire, sayım. Stok elle yazılmaz, hareketlerin toplamından hesaplanır.
- **Hızlı satış:** Nakit, kart, veresiye. Stok yetmezse veya müşterinin risk limiti aşılırsa satış yapılmaz.
- **Müşteri hesabı:** Borç, tahsilat, ekstre.
- **Stok kartı:** Bir ürünün bütün giriş ve çıkışları; stoğun nasıl oluştuğu satır satır görünür.
- **İptal:** Satış, mal girişi ve tahsilat silinmez; ters kayıtla geri alınır, kimin neden iptal ettiği yazılır.
- **Yapay zekâ:** ML.NET ile önümüzdeki 30 günün satış tahmini ve sipariş önerisi.
- **Rapor:** Satış fişi ve stok raporu (yazdırma, PDF), listeleri Excel'e aktarma.
- **Toplu zam:** Bir kategorinin fiyatları yüzdeyle artırılır; eski satışlar değişmez.
- **Görünüm:** Açık, koyu ve mavi tema.
- **Roller:** Patron, satış elemanı, depocu. Maliyet ve kârı yalnızca patron görür.

## Teknolojiler

| Alan | Kullanılan |
|---|---|
| Dil / platform | C#, .NET 10, Windows Forms |
| Arayüz | DevExpress WinForms 26.2 (GridControl, LayoutControl, ChartControl, AccordionControl, XtraReports) |
| Veritabanı | SQLite, Entity Framework Core 10 (Code First, migration) |
| Yapay zekâ | ML.NET 5 (SSA ile zaman serisi tahmini) |
| Test | xUnit |

## Çalıştırma

Gerekenler: Windows 10/11 ve Visual Studio 2026 (**.NET masaüstü geliştirme** iş yükü).

1. Projeyi kısa bir klasöre indir (örneğin `C:\Projeler\YapiStok`). Çok uzun yollarda SQLite kütüphanesi yüklenemiyor.
2. DevExpress deneme ya da lisans anahtarını (`DevExpress_License.txt`) `%AppData%\DevExpress` klasörüne koy. Anahtar bu depoda yoktur.
3. `YapiStok.slnx` dosyasını Visual Studio ile aç. Paketler NuGet.org'dan kendiliğinden iner; ilk seferde birkaç dakika sürer.
4. **F5**'e bas. Başlangıç projesi `YapiStok.UI` olarak ayarlıdır.
5. İlk açılışta patron hesabını oluştur ve giriş yap. Ana ekrandaki **Örnek veri yükle** düğmesi, programı denemek için bir yıllık örnek kayıt ekler.

Testler: `dotnet test tests/YapiStok.Tests`

Veritabanı, programın çalıştığı klasörün altındaki `Veri` klasöründe oluşur. Yeri `appsettings.json` ile değişir;
bu dosya ilk açılışta `appsettings.ornek.json` dosyasından üretilir ve depoya gönderilmez.

## Proje yapısı

```
src/YapiStok.Core       Varlıklar, iş kuralları, arayüzler, hata sınıfları
src/YapiStok.Data       EF Core, SQLite, repository ve iş birimi
src/YapiStok.Business   Servisler ve ML.NET tahmini
src/YapiStok.UI         DevExpress ekranları ve raporlar
tests/YapiStok.Tests    49 test
docs/MIMARI.md          Veritabanı (ER) ve sınıf (UML) diyagramları
```

## Yapay zekâ kullanımı

- **Uygulama özelliği:** ML.NET ile satış tahmini. Bilgisayarda çalışır, dışarıya veri göndermez.
- **Geliştirme yardımı:** Kodun yazılmasında Claude Code'dan yararlanıldı; bu commit'lerde `Co-Authored-By` satırıyla belirtilmiştir.
