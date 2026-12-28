# İnşaat Malzemeleri Stok Takip Otomasyonu – Mimari

## Katmanlar

```mermaid
flowchart TD
    UI["YapiStok.UI<br/>DevExpress ekranları"] --> Business["YapiStok.Business<br/>servisler, ML.NET"]
    UI --> Data["YapiStok.Data<br/>EF Core, SQLite"]
    Business --> Core["YapiStok.Core<br/>varlıklar, kurallar, arayüzler"]
    Data --> Core
```

`Business`, `Data` katmanını tanımaz; veritabanına `Core` içindeki `IIsBirimiFabrikasi` arayüzüyle ulaşır.
İkisini birbirine bağlayan tek yer `YapiStok.UI/Uygulama.cs` dosyasıdır.

## Veritabanı (ER)

```mermaid
erDiagram
    Kategoriler ||--o{ Urunler : "içerir"
    Urunler ||--o{ StokHareketleri : "hareketi"
    Urunler ||--o{ SatisSatirlari : "satılır"
    Satislar ||--|{ SatisSatirlari : "satırları"
    Satislar |o--o{ StokHareketleri : "doğurur"
    Satislar |o--o{ CariHareketler : "doğurur"
    Musteriler |o--o{ Satislar : "alır"
    Musteriler ||--o{ CariHareketler : "hesabı"

    Kategoriler { int Id PK
        string Ad }
    Urunler { int Id PK
        string Tur "Paketli, Demir, Seramik"
        string Ad
        int KategoriId FK
        decimal SatisFiyati
        decimal KdvOrani
        decimal KritikStok
        decimal OrtalamaMaliyet
        bool Bolunebilir "yalnızca Paketli"
        bool Aktif }
    StokHareketleri { int Id PK
        string Tur "MalGirisi, MalGirisiIptali, SatisCikisi, SatisIptali, Fire, SayimFarki"
        int UrunId FK
        int SatisId FK "boş olabilir"
        int GirisId FK "iptal edilen giriş"
        decimal Etki "giriş +, çıkış -"
        decimal BirimMaliyet
        datetime Tarih
        string KullaniciAdi }
    Musteriler { int Id PK
        string Ad
        bool VeresiyeIzni
        decimal RiskLimiti }
    Satislar { int Id PK
        string FisNo UK
        datetime Tarih
        int OdemeTuru
        int MusteriId FK "boş olabilir"
        decimal ToplamTutar
        int Durum
        string IptalNedeni }
    SatisSatirlari { int Id PK
        int SatisId FK
        int UrunId FK
        string UrunAdi "satış anındaki"
        decimal Miktar
        string Birim
        decimal BirimFiyat "satış anındaki"
        decimal BirimMaliyet "satış anındaki"
        decimal Tutar }
    CariHareketler { int Id PK
        int MusteriId FK
        int SatisId FK "boş olabilir"
        int IptalEdilenId FK "iptal edilen tahsilat"
        int Tur
        decimal Tutar "borç +, ödeme -" }
    Kullanicilar { int Id PK
        string KullaniciAdi UK
        string SifreOzeti
        int Rol }
```

- **Stok tablosu yoktur:** stok = `StokHareketleri.Etki` toplamı. **Borç alanı yoktur:** borç = `CariHareketler.Tutar` toplamı.
- `GirisId` ve `IptalEdilenId` kendi tablosuna bağlanır ve tekildir (unique): bir kayıt en fazla bir kez iptal edilebilir.
- `Kullanicilar` tablosu ilişkisizdir; kayıtlara kullanıcının adı yazılır.
- Ürün ve stok hareketi aileleri tek tabloda durur (Table Per Hierarchy); `Tur` sütunu hangi sınıf olduğunu söyler.

## Sınıflar (UML)

```mermaid
classDiagram
    class TemelVarlik { <<abstract>>
        +int Id
        +bool Aktif
        +PasifeAl()
        +AktifeAl() }
    class Urun { <<abstract>>
        +string Ad
        +decimal SatisFiyati
        +decimal OrtalamaMaliyet
        +TurAdi* string
        +AnaBirim* string
        #Carpanlar* Dictionary
        +AnaBirimeCevir(miktar, birim) decimal
        +MaliyetiGuncelle(...)
        +MaliyetiYenidenHesapla(hareketler)
        +ZamYap(yuzde) }
    class PaketliUrun { +decimal PaketIciMiktar
        +bool Bolunebilir
        +AnaBirimeCevir(miktar, birim) decimal }
    class DemirUrun { +decimal CapMm
        +decimal BoyMetre }
    class SeramikUrun { +decimal KutuMetrekare
        +AnaBirimeCevir(miktar, birim) decimal }
    class StokHareketi { <<abstract>>
        +decimal Etki
        +TurAdi* string
        +MaliyetiEtkiler bool }
    class Satis { -List~SatisSatiri~ satirlar
        +decimal ToplamTutar
        +SatirEkle(urun, miktar, birim)
        +IptalEt(kullanici, neden) }

    TemelVarlik <|-- Urun
    TemelVarlik <|-- StokHareketi
    TemelVarlik <|-- Satis
    TemelVarlik <|-- Musteri
    TemelVarlik <|-- CariHareket
    TemelVarlik <|-- Kategori
    TemelVarlik <|-- Kullanici
    TemelVarlik <|-- SatisSatiri
    Urun <|-- PaketliUrun
    Urun <|-- DemirUrun
    Urun <|-- SeramikUrun
    StokHareketi <|-- MalGirisi
    StokHareketi <|-- MalGirisiIptali
    StokHareketi <|-- SatisCikisi
    StokHareketi <|-- SatisIptali
    StokHareketi <|-- FireCikisi
    StokHareketi <|-- SayimFarki
    Satis *-- SatisSatiri
    SatisSatiri --> Urun
```

```mermaid
classDiagram
    class ITahminMotoru { <<interface>>
        +TahminEt(gunlukSatislar, gunSayisi) TahminSonucu }
    class IRepository~T~ { <<interface>>
        +Sorgu() IQueryable~T~
        +Getir(id) T
        +Ekle(varlik) }
    class IIsBirimi { <<interface>>
        +Repository~T~()
        +Kaydet() }
    class TemelServis { <<abstract>> }
    class TemelListeSayfasi~T~ { <<abstract>>
        #VeriGetir()* List~T~
        #AramaMetni(satir)* string }
    class TemelKartFormu { <<abstract>>
        #KaydetIslemi()* }
    class TemelGirisFormu { <<abstract>>
        #TamamIslemi()* }

    ITahminMotoru <|.. MlNetTahminMotoru
    ITahminMotoru <|.. OrtalamaTahminMotoru
    IRepository~T~ <|.. Repository~T~
    IIsBirimi <|.. IsBirimi
    TemelServis <|-- SatisServisi
    TemelServis <|-- UrunServisi
    TemelServis <|-- TahminServisi
    TahminServisi o-- ITahminMotoru
    TemelListeSayfasi~T~ <|-- UrunlerSayfasi
    TemelListeSayfasi~T~ <|-- SatislarSayfasi
    TemelKartFormu <|-- UrunFormu
    TemelGirisFormu <|-- GirisFormu
    TemelGirisFormu <|-- IlkKurulumFormu
```
