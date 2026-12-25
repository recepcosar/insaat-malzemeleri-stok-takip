using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.Core.Yardimcilar;
using YapiStok.UI.Formlar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Sayfalar;

public class KategorilerSayfasi : TemelListeSayfasi<Kategori>
{
    public KategorilerSayfasi(Uygulama uygulama) : base(uygulama, "Kategoriler")
    {
        DugmeEkle("Yeni", "icon%20builder/actions_add", () => AdSorVeKaydet("Yeni kategori", "", ad => uygulama.Urunler.KategoriEkle(ad)));
        SatirDugmesiEkle("Düzenle", "dashboards/edit", Duzenle);
        SatirDugmesiEkle("Sil / geri getir", "icon%20builder/actions_trash", k =>
        {
            if (Ekran.Dene(() => uygulama.Urunler.KategoriAktifligiDegistir(k.Id))) Yenile();
        });
        Gorunum.KolonEkle(nameof(Kategori.Ad), "Kategori", 300);
        Gorunum.KolonEkle(nameof(Kategori.Aktif), "Kullanımda", 80);
    }

    protected override List<Kategori> VeriGetir() => Uygulama.Urunler.Kategoriler(pasiflerDahil: true);
    protected override string AramaMetni(Kategori k) => TurkceMetin.Sadelestir(k.Ad);
    protected override void CiftTiklandi() => Duzenle(Secili!);

    private void Duzenle(Kategori k) => AdSorVeKaydet("Kategoriyi düzenle", k.Ad, ad => Uygulama.Urunler.KategoriGuncelle(k.Id, ad));

    private void AdSorVeKaydet(string baslik, string ilkDeger, Action<string> kaydet)
    {
        if (Ekran.MetinSor(baslik, "Kategori adı:", ilkDeger) is string ad && Ekran.Dene(() => kaydet(ad))) Yenile();
    }
}

public class KullanicilarSayfasi : TemelListeSayfasi<Kullanici>
{
    public KullanicilarSayfasi(Uygulama uygulama) : base(uygulama, "Kullanıcılar")
    {
        DugmeEkle("Yeni", "icon%20builder/actions_add", () => FormAc(new KullaniciFormu(uygulama)));
        SatirDugmesiEkle("Düzenle", "dashboards/edit", k => FormAc(new KullaniciFormu(uygulama, k)));
        SatirDugmesiEkle("Sil / geri getir", "icon%20builder/actions_trash", k =>
        {
            if (Ekran.Dene(() => uygulama.Kullanicilar.AktifligiDegistir(k.Id))) Yenile();
        });
        Gorunum.KolonEkle(nameof(Kullanici.KullaniciAdi), "Kullanıcı adı", 150);
        Gorunum.KolonEkle(nameof(Kullanici.AdSoyad), "Ad soyad", 220);
        Gorunum.KolonEkle(nameof(Kullanici.Rol), "Rol", 120);
        Gorunum.KolonEkle(nameof(Kullanici.Aktif), "Aktif", 70);
        Gorunum.CustomColumnDisplayText += (_, e) => { if (e.Value is Rol rol) e.DisplayText = rol.Metin(); };
    }

    protected override List<Kullanici> VeriGetir() => Uygulama.Kullanicilar.Listele();
    protected override string AramaMetni(Kullanici k) => TurkceMetin.Sadelestir($"{k.KullaniciAdi} {k.AdSoyad}");
    protected override void CiftTiklandi() => FormAc(new KullaniciFormu(Uygulama, Secili));
}

public class MusterilerSayfasi : TemelListeSayfasi<MusteriOzeti>
{
    private readonly CheckEdit _pasifler;

    public MusterilerSayfasi(Uygulama uygulama) : base(uygulama, "Müşteriler")
    {
        DugmeEkle("Yeni", "icon%20builder/actions_add", () => FormAc(new MusteriFormu(uygulama)));
        SatirDugmesiEkle("Düzenle", "dashboards/edit", m => FormAc(new MusteriFormu(uygulama, m.Id)));
        SatirDugmesiEkle("Tahsilat al", "icon%20builder/business_money", m => FormAc(new TahsilatFormu(uygulama, m)));
        SatirDugmesiEkle("Ekstre", "outlook%20inspired/customerprofilereport", m => FormAc(new EkstreFormu(uygulama, m)));
        if (uygulama.Oturum.Kullanici.Yonetebilir)
            SatirDugmesiEkle("Sil / geri getir", "icon%20builder/actions_trash", m =>
            {
                if (Ekran.Dene(() => uygulama.Musteriler.AktifligiDegistir(m.Id))) Yenile();
            });
        ExcelDugmesiEkle();
        _pasifler = PasifKutusuEkle();

        Gorunum.KolonEkle(nameof(MusteriOzeti.Ad), "Müşteri", 240);
        Gorunum.KolonEkle(nameof(MusteriOzeti.Telefon), "Telefon", 130);
        Gorunum.KolonEkle(nameof(MusteriOzeti.VeresiyeIzni), "Veresiye", 80);
        Gorunum.KolonEkle(nameof(MusteriOzeti.RiskLimiti), "Risk limiti", 130, Ekran.ParaBicimi);
        Gorunum.KolonEkle(nameof(MusteriOzeti.Bakiye), "Borcu", 130, Ekran.ParaBicimi);
    }

    protected override List<MusteriOzeti> VeriGetir() => Uygulama.Musteriler.Listele(_pasifler.Checked);
    protected override string AramaMetni(MusteriOzeti m) => m.AramaMetni;
    protected override string AltBilgi(List<MusteriOzeti> g)
        => $"{g.Count} müşteri  ·  toplam alacak {g.Sum(m => m.Bakiye).ToString(Ekran.ParaBicimi)}";
    protected override void CiftTiklandi() => FormAc(new EkstreFormu(Uygulama, Secili!));
}
