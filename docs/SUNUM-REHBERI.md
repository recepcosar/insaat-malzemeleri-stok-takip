# Sunum rehberi

Bu dosya sunuma hazırlanman için. Cümleleri ezberleme; ilgili dosyayı açıp kodu görerek oku.

## 0. Önce bu beş fikri kavra

Programdaki her şey bunlara dayanıyor. Bunları anladıysan hocanın sorularının çoğuna kendin cevap verirsin.

**1. Stok yazılmaz, toplanır.** Veritabanında "stok = 289" diye bir sayı yok; yalnızca giriş ve çıkışlar var.
PVC süpürgelik için 6.000 giriş − 5.711 çıkış = 289 (sen satış yaptıkça değişir). Görmek için: **Ürünler ve stok** → ürünü seç → **Stok kartı**.
Müşterinin borcu da aynı mantık: **Müşteriler** → **Ekstre**.

**2. Silinmez, tersi yazılır.** 80 torbalık girişi yanlış yazdıysan o satır durur, altına −80 torbalık "Giriş iptali" eklenir.
Toplam düzelir, kimin neden düzelttiği de belli olur. Muhasebede de böyle yapılır.

**3. Her ürün kendi birimini bilir.** Satış ekranı "20 m²" ya da "1 palet" der, çevirme işini ürüne bırakır. Aynı metot, üç davranış:

| Ürün | `AnaBirimeCevir` ne yapar? | Örnek |
|---|---|---|
| Seramik | Yukarı, tam kutuya yuvarlar | 20 m² → 14 kutu |
| Yapıştırıcı, PVC, boya, derz dolgu | Tam çıkmazsa reddeder | 1,5 torba → hata; yarım palet → 25 torba |
| Demir (örnek veride yok) | Ata sınıfın hesabı yeter: çarpar | 1 ton → 1.000 kg |

**4. Ya hepsi ya hiçbiri.** Veresiye satışta üç şey birden yazılır: fiş, stok çıkışı, borç. Biri olmazsa hiçbiri yazılmaz (transaction).

**5. Maliyet ortalamadır.** 100 torbayı 240 ₺'den, 300 torbayı 260 ₺'den aldın: (100×240 + 300×260) ÷ 400 = **255 ₺**.
Kâr hesabında satış fiyatından önce KDV çıkarılır, çünkü KDV işletmenin parası değildir: 385 ÷ 1,20 = 320,83 ₺; kâr 65,83 ₺.

## 1. Projeyi 30 saniyede anlat

"Projemin adı İnşaat Malzemeleri Stok Takip Otomasyonu. İnşaat malzemesi satan bir işletmenin stok,
satış ve veresiye takibini yapıyor.
Buradaki asıl zorluk ürünlerin farklı ölçülerle satılması: seramik kutuyla ya da m² ile, yapıştırıcı torbayla, süpürgelik boyla.
Bunu kalıtım ve çok biçimlilikle çözdüm. Ayrıca ML.NET ile geçmiş satışlardan önümüzdeki 30 günü tahmin edip
sipariş öneriyor."

## 2. Canlı demo (yaklaşık 10 dakika)

Sunumdan önce: **Kullanıcılar → Yeni** ile bir satış elemanı hesabı aç (15. adım için).
Örnek veri yüklüyse başka hazırlık gerekmez. Boş programda patron hesabını oluşturup ana ekrandaki **Örnek veri yükle**'ye bas;
düğme bir kez kullanılır, yüklendikten sonra görünmez.

| # | Yap | Söyle |
|---|---|---|
| 1 | Ana ekranı göster | "Bugünkü satış, müşterilerden alacak ve stok değeri üstte. Kritik stoğa düşen ürünler sağda." |
| 2 | **Ürünler ve stok** → aramaya `supurgelik` yaz | "Türkçe karakter yazmadan da buluyor, kelimelerin sırası da önemli değil. Stok hem boy hem paket olarak gösteriliyor." |
| 3 | **Hızlı satış** → `gri yapistirici` yaz, Enter → birimi `palet` yap | "1 palet = 50 torba; stoktan 50 torba düşecek." |
| 4 | `yer ser` yaz, Enter → birim `m²`, miktar `20` | "Kutu bölünmez: 20 m² için 14 kutu satılıyor. Burada override var." |
| 5 | Seramiğin miktarına `0` yaz, `Esc` ile geri al. Yapıştırıcının birimini `torba` yapıp `1,5` yaz, sonra yine 1 palet yap | "Hatalı girişi hücreden çıkmadan yakalıyor. Torba yarım satılmaz; bu kural ürünün kendi sınıfında." |
| 6 | **Veresiye** seç, müşteri seçmeden tamamla | "Müşteri seçmelisin diyor; sepet kaybolmuyor." |
| 7 | `Kuzeytepe İnşaat` seç, tamamla, fişi aç (27.930 ₺) | "Rapor XtraReports ile. PDF'e çevrilebilir." |
| 8 | **Müşteriler** → Ekstre | "Borç, sattığım tutar kadar arttı." |
| 9 | **Satışlar** → satışı iptal et, neden yaz | "Silinmedi. Üstü çizildi, nedeni yazıldı." |
| 10 | **Stok hareketleri** | "İptal, artı yönde ters kayıt olarak burada." |
| 11 | **Ürünler ve stok** → Seramik Yapıştırıcısı Gri → **Stok kartı** | "Stok sayı olarak tutulmuyor, bu satırların toplamı. Yanlış giriş de buradan ters kayıtla iptal ediliyor." |
| 12 | **Ürünler ve stok** → **Toplu zam** → Kalekim, %10. Sonra **Satışlar**'dan 7. adımdaki fişi aç | "Yeni fiyat arttı, eski fişin tutarı aynı." |
| 13 | Sağ üstten **Tema: Koyu**, sonra **Mavi** | "Renkler formda değil DevExpress skin'inde. Tek satırla bütün program değişiyor." |
| 14 | **Sipariş önerisi** → **PVC Lambri** satırına tıkla | Yapay zekâ bölümünü anlat (4. başlık). Altta iki yöntemin sapması yan yana yazıyor. |
| 15 | Çıkış yap, satış elemanıyla gir (önceden oluştur) | "Maliyet ve kâr yok, menü de kısaldı." |

## 3. Hangi OOP kavramı nerede?

| Kavram | Dosya | Nasıl anlatırsın |
|---|---|---|
| **Kapsülleme** | [Urun.cs](../src/YapiStok.Core/Varliklar/Urun.cs), [Satis.cs](../src/YapiStok.Core/Varliklar/Satis.cs) | Fiyat eksi olamaz, çünkü `set` içinde kontrol var. `OrtalamaMaliyet` `private set`. Satış satırları dışarıya salt okunur verilir. |
| **Kalıtım** | [DemirUrun.cs](../src/YapiStok.Core/Varliklar/DemirUrun.cs) | Ad, fiyat, KDV gibi ortak alanlar `Urun`'da. Demir yalnızca çap ve boyu ekler. |
| **Soyut sınıf** | [Urun.cs](../src/YapiStok.Core/Varliklar/Urun.cs) | "Ürün" diye bir şey satılmaz; seramik, boya satılır. O yüzden `new Urun()` yazılamaz. |
| **Çok biçimlilik** | [SeramikUrun.cs](../src/YapiStok.Core/Varliklar/SeramikUrun.cs) | `AnaBirimeCevir` tek çağrı; seramikte tam kutuya yuvarlar, yapıştırıcıda yarım torbayı reddeder, demirde kiloya çevirir. Satış kodunda `if (seramik ise)` yok. |
| **Interface** | [ITahminMotoru.cs](../src/YapiStok.Core/Arayuzler/ITahminMotoru.cs) | ML.NET ve basit ortalama aynı sözleşmeyi uygular; servis hangisi olduğunu bilmez. |
| **Generic** | [Repository.cs](../src/YapiStok.Data/Depolar/Repository.cs), [TemelListeSayfasi.cs](../src/YapiStok.UI/Ortak/TemelListeSayfasi.cs) | Tek `Repository<T>` bütün tablolara yeter. Arama ve Excel bir kez yazıldı. |
| **Koleksiyonlar** | [SatisServisi.cs](../src/YapiStok.Business/Servisler/SatisServisi.cs) | Sepet `List`, kalan stok `Dictionary` (ürün → miktar). |
| **Hata yönetimi** | [IsKuraliHatasi.cs](../src/YapiStok.Core/Hatalar/IsKuraliHatasi.cs), [Ekran.cs](../src/YapiStok.UI/Ortak/Ekran.cs) | Kendi hata sınıflarım var. Kural hatası uyarı, beklenmeyen hata ayrı gösterilir ve günlüğe yazılır. |
| **Katmanlı yapı** | [MIMARI.md](MIMARI.md) | Formda SQL veya iş kuralı yok. Her katmanın tek görevi var. |

**Hocaya gösterilecek en iyi yer:** `SatisServisi.SatisYap`. "SATIŞI TAMAMLA"ya basınca sırayla şunlar olur:

1. Form, sepeti servise verir.
2. Servis yetkiyi kontrol eder ve transaction başlatır.
3. Her ürün miktarını kendi yöntemiyle ana birime çevirir (çok biçimlilik).
4. Stok yetmiyorsa `YetersizStokHatasi` fırlar.
5. Stok çıkışları, veresiyeyse borç ve fiş eklenir.
6. `Kaydet()` hepsini birden yazar. Arada hata çıkarsa hiçbiri yazılmaz.

## 4. Yapay zekâ

- **Ne yapıyor?** Ürünün son bir yıldaki günlük satışına bakıp önümüzdeki 30 günü tahmin ediyor. Öneri = beklenen satış + kritik stok − eldeki stok.
- **Hangi algoritma?** ML.NET'in SSA yöntemi. Satış geçmişini eğilim, tekrar eden düzen ve gürültü olarak ayırıyor; ilk ikisini ileri taşıyor.
- **Doğru mu, nereden biliyorsun?** Geri testle: son 30 günü modelden saklıyorum, tahmin ettirip gerçekle karşılaştırıyorum. Aynı şeyi basit ortalamaya da yaptırıyorum; hangisi az saptıysa o kullanılıyor.
- **Sonuç ne?** 30 Aralık için hesaplandığında 12 ürünün 7'sinde ML.NET daha iyi. PVC Lambri'de ML.NET %7, basit ortalama %14 sapıyor. Yeni satış girersen rakamlar biraz oynar, ekrandakini söyle.
- **ML.NET neden her üründe kazanmıyor?** Günde birkaç müşterinin aldığı üründe satış çok dalgalı; ayrıca model yalnızca bir yıl gördüğü için yıllık mevsimi öğrenemiyor. İki yöntemi bu yüzden yarıştırıyorum: hangisi az saptıysa program onu seçiyor.
- **Sınırı ne?** Veri uydurma ve haftalık düzeni ben koydum; bu sonuç gerçek işletmede aynı başarıyı kanıtlamaz. Ayrıca stok bittiği günlerde satış 0 görünür, model talebi düşük sanabilir.

## 5. Hocanın sorabilecekleri

**Bu veriler gerçek mi?** Hayır, programı denemek için üretilmiş örnek kayıtlar; gerçek bir işletmeye ait değil. [OrnekVeriServisi.cs](../src/YapiStok.Business/Servisler/OrnekVeriServisi.cs) dükkânın bir yılını gün gün oynatıyor: sabah eksilen mal geliyor, seramik alan müşteri yanında yapıştırıcı ve derz dolgu da alıyor, fiyatlar üç ayda bir zamlanıyor, cuma günleri borçlar ödeniyor. Fiyatları 2026 sonundaki piyasaya yakın seçtim.

**Neden soyut sınıf, neden interface değil?** `Urun`'da ortak kod ve alan var (ad, fiyat, maliyet hesabı); bunu soyut sınıf taşır. `ITahminMotoru`'nda ortak kod yok, yalnızca "şunu yapabilmelisin" sözleşmesi var.

**`virtual` ile `abstract` farkı?** `abstract` metodun gövdesi yoktur, alt sınıf yazmak zorundadır (`TurAdi`). `virtual` metodun gövdesi vardır, isteyen değiştirir (`AnaBirimeCevir`; seramik ve paketli ürün değiştirdi, demir olduğu gibi kullanıyor).

**`override` içinde `base` ne işe yarıyor?** Seramik önce ata sınıfın hesabını kullanıyor, sonra yukarı yuvarlıyor. Aynı kodu iki kez yazmıyorum.

**Stok neden tabloda bir sütun değil?** Yalnızca sayı tutsam neden değiştiği bilinmezdi. Hareketleri tutunca kim, ne zaman, neden sorularının cevabı kalıyor. Bedeli her seferinde toplama yapmak; bu boyutta fark edilmiyor.

**Mal girişini yanlış yazarsan?** Stok kartından iptal edilir. Giriş silinmez, ters kaydı atılır; ortalama maliyet de kalan hareketlerden baştan hesaplanır ([Urun.cs](../src/YapiStok.Core/Varliklar/Urun.cs) → `MaliyetiYenidenHesapla`).

**O maldan satmışsan?** Stok eksiye düşecekse program iptal etmez. Önce doğru giriş eklenir, sonra yanlış olan iptal edilir. Arada yapılan satışların kârı eski maliyetle kalır, çünkü satış satırı o günkü maliyeti kopyalamıştır.

**Parasını tahsil ettiğin veresiye satışı iptal edersen?** Müşterinin bakiyesi eksiye döner, yani dükkândan alacaklıdır; sonraki veresiyesinden düşer. Tahsilat kaydı değişmez.

**Borcu olan müşteriyi silersen?** Program izin vermez: "hesabı kapanmamış" der. Silinen müşteri listede görünmediği için alacak gözden kaçardı.

**Yanlış bilgi girersen?** Doğrulama varlıkların kendisinde: fiyat 0 olamaz, telefona harf yazılamaz, iptal nedeni boş bırakılamaz ([Dogrula.cs](../src/YapiStok.Core/Yardimcilar/Dogrula.cs)). Form yalnızca mesajı gösterir.

**Aynı kaydı iki kez iptal edersen?** Servis kontrol ediyor; ayrıca veritabanında tekil (unique) indeks var, kod hata yapsa bile ikinci iptal yazılamaz.

**Migration nedir, örneğin var mı?** Veritabanı şemasının sürüm kaydıdır. `Migrations` klasöründe üç tane var. İkincisi "bölünebilir mi" ve "satış günündeki ürün adı" sütunlarını ekliyor, eski kayıtları da dolduruyor. Program açılırken eksik olanlar kendiliğinden uygulanıyor; veri kaybolmuyor.

**Transaction nedir, neden var?** Birlikte olması gereken işlemlerin ya hepsi ya hiçbiri yazılır. Fiş yazılıp stok düşmeden elektrik gitse kayıt bozulurdu.

**İki kişi aynı anda son ürünü satarsa?** Transaction yazma kilidini en başta alıyor, ikinci satış bekliyor ve güncel stoğu görüyor. Bunun testi var: 10 torbayı 8 iş aynı anda 3'er 3'er satmaya çalışıyor, yalnızca 3'ü başarıyor.

**Neden SQLite?** Tek dosya, kurulum istemiyor, tek bilgisayar için yeterli. EF Core kullandığım için başka veritabanına geçişte asıl değişiklik `Data` katmanında olur; migration'ların yeniden üretilmesi gerekir.

**EF Core ne yapıyor?** Sınıflarla tablolar arasında çeviri yapıyor (ORM). LINQ yazıyorum, SQL'e çeviriyor. Tabloları da sınıflardan üretiyor; buna Code First ve migration deniyor.

**Kalıtımı tabloya nasıl koydun?** Table Per Hierarchy: demir, seramik ve paketli ürün tek tabloda, `Tur` sütunu hangisi olduğunu söylüyor. Bedeli bazı sütunların boş kalması.

**Repository neden var?** Servisler EF Core'u tanımıyor, yalnızca arayüzü biliyor.

**Şifreler nasıl saklanıyor?** Kendisi saklanmıyor. PBKDF2 ile geri çevrilemeyen özet tutuluyor; rastgele tuz sayesinde aynı şifrenin özeti bile farklı çıkıyor.

**Neden `double` değil `decimal`?** `double` ikilik sistemde tutulduğu için 0,1 gibi sayıları tam saklayamaz, para hesabında kuruş kayar.

**Zam yapınca eski satışlar değişir mi?** Hayır. Ürün adı, fiyat ve maliyet satış anında satıra kopyalanıyor. Ürünün adını değiştirsen bile eski fişte eski adı kalır.

**Ürünlerin arasında demir yok, `DemirUrun` neden var?** Program tek bir dükkâna bağlı değil; demir satan işletme **Yeni ürün → Tür: Demir** ile ekler. Üçüncü bir tür, satış koduna dokunmadan yeni davranış eklenebildiğini de gösteriyor.

**Kategori ile ürün türü farkı?** Kategori yalnızca gruplama; kullanıcı istediğini açar. Tür ise davranıştır ve koddaki sınıftır: birimin nasıl çevrileceğini o belirler.

**Demirin boyunu nasıl hesapladın?** Metre ağırlığı = çap² ÷ 162. Ø12 için 12 metrelik boy yaklaşık 10,67 kg; 20 ton 1.875 boy eder.

**Dosyaların adı neden YapiStok?** Projenin koddaki kısa adı. Sınıf ve klasör adlarında uzun ad ve Türkçe karakter kullanmamak için.

**Formları neden tasarımcıyla yapmadın?** Ekranların çoğu ortak bir ata sınıftan türüyor. Generic ve soyut ata sınıflarda tasarımcı çalışmaz; kodla kurunca ortak kısım tek yerde kaldı.

**Giriş ekranındaki tuğla duvar resim mi?** Hayır, kodla çiziliyor. `Panel`'den türettim, `OnPaint` metodunu `override` ettim; iç içe iki döngü tuğlaları sıra sıra çiziyor ([TuglaDuvarPaneli.cs](../src/YapiStok.UI/Ortak/TuglaDuvarPaneli.cs)). Giriş ve ilk kurulum pencereleri aynı soyut sınıftan türüyor, yalnızca kutuları farklı.

**DevExpress'ten neler kullandın?** GridControl, LayoutControl, AccordionControl, ChartControl (çubuk, çizgi, pasta), skin (tema), SearchLookUpEdit, SpinEdit, XtraMessageBox ve XtraReports.

**Tema nasıl çalışıyor?** [Temalar.cs](../src/YapiStok.UI/Ortak/Temalar.cs) içinde bir `Dictionary<string, Action>` var: adın karşısında çalışacak metot duruyor. Seçim `appsettings.json` dosyasına yazılıyor, program aynı temayla açılıyor.

**Toplu zamda yarıda hata olursa?** Bütün fiyatlar bellekte değişir, `Kaydet()` hepsini tek seferde yazar. Yarısı zamlı yarısı zamsız kalmaz.

**Raporda neden İngilizce kırmızı yazı var?** DevExpress'in değerlendirme sürümü uyarısı.

**Bu kodu sen mi yazdın?** Doğruyu söyle: "Claude Code'dan yardım aldım, föyde istendiği için raporda ve commit'lerde belirttim. İstediğiniz sınıfı açıp anlatabilirim." Bunu rahat söyleyebilmenin yolu 6. başlık.

## 6. Sunumdan önce kendin yap

Bu üç işi kendin yaz ve kendi commit'in olarak at. Kodu anlamanın en hızlı yolu bu; canlı değişiklik istenirse de hazır olursun.

1. **Isınma (5 dk):** [KartSayfalari.cs](../src/YapiStok.UI/Sayfalar/KartSayfalari.cs) içindeki `KategorilerSayfasi` kurucusuna `ExcelDugmesiEkle();` satırını ekle. Düğmenin kodu ata sınıfta hazır, sen yalnızca çağırıyorsun: kalıtım budur. İstersen [Temalar.cs](../src/YapiStok.UI/Ortak/Temalar.cs) sözlüğüne kendi temanı da ekle.
2. **Yeni ödeme kuralı (15 dk):** [SatisServisi.cs](../src/YapiStok.Business/Servisler/SatisServisi.cs) içinde veresiye satışa en az tutar koy (örneğin 500 ₺ altı veresiye olmasın, `IsKuraliHatasi` fırlat). Sonra bir test yaz.
3. **Yeni tahmin motoru (30 dk):** `ITahminMotoru` uygulayan `GecenHaftaTahminMotoru` yaz: son 7 günü tekrar etsin. [Uygulama.cs](../src/YapiStok.UI/Uygulama.cs) içindeki motor listesine ekle. Ekranda üçüncü motor olarak geri teste girdiğini göreceksin; `TahminServisi`'ne hiç dokunmadın. Interface'in ne işe yaradığının en iyi kanıtı bu.

## 7. Raporda (8 başlık) neyi nereden alırsın?

| Başlık | Kaynak |
|---|---|
| Kapak; özet ve amaç | Sen yaz (1. başlık başlangıç olabilir) |
| Teknolojiler | [README](../README.md) |
| Veritabanı tasarımı | [MIMARI.md](MIMARI.md), ER diyagramı |
| Sınıf yapısı ve OOP | [MIMARI.md](MIMARI.md) UML diyagramları ve bu dosyanın 3. başlığı |
| Ekran görüntüleri | [ekranlar](ekranlar) klasörü ya da kendi aldıkların |
| Zorluklar ve çözümler | Sen yaz. Gerçekten yaşananlar: SQLite'ın desteklemediği sorgu, uzun klasör yolu, raporun üç sayfaya taşması |
| Sonuç, depo linki, kaynaklar, yapay zekâ kullanımı | Sen yaz |
