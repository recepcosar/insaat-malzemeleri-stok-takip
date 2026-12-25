using DevExpress.XtraEditors;
using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Formlar;

public class MusteriFormu : TemelKartFormu
{
    private readonly Uygulama _uygulama;
    private readonly int? _id;
    private readonly TextEdit _ad = MetinKutusu();
    private readonly TextEdit _telefon = MetinKutusu();
    private readonly CheckEdit _izin = new() { Text = "Veresiye satış yapılabilir" };
    private readonly SpinEdit _limit = SayiKutusu();

    public MusteriFormu(Uygulama uygulama, int? id = null) : base(id is null ? "Yeni müşteri" : "Müşteriyi düzenle")
    {
        _uygulama = uygulama;
        _id = id;
        SatirEkle("Ad / unvan", _ad);
        SatirEkle("Telefon", _telefon);
        SatirEkle("", _izin);
        SatirEkle("Risk limiti (₺)", _limit);

        if (id is int mevcut)
        {
            var m = uygulama.Musteriler.Getir(mevcut);
            _ad.Text = m.Ad;
            _telefon.Text = m.Telefon ?? "";
            _izin.Checked = m.VeresiyeIzni;
            _limit.Value = m.RiskLimiti;
        }
        // Ekranda kapatmak kolaylık içindir; asıl yetki kontrolü serviste yapılır.
        _izin.Enabled = _limit.Enabled = uygulama.Oturum.Kullanici.Yonetebilir;
    }

    protected override void KaydetIslemi()
    {
        if (_id is null)
            _uygulama.Musteriler.Ekle(new Musteri(_ad.Text, _telefon.Text, _izin.Checked, _limit.Value));
        else
            _uygulama.Musteriler.Guncelle(_id.Value, m =>
            {
                m.Ad = _ad.Text;
                m.Telefon = _telefon.Text;
                m.VeresiyeIzni = _izin.Checked;
                m.RiskLimiti = _limit.Value;
            });
    }
}

public class TahsilatFormu : TemelKartFormu
{
    private readonly Uygulama _uygulama;
    private readonly MusteriOzeti _musteri;
    private readonly SpinEdit _tutar = SayiKutusu();
    private readonly TextEdit _aciklama = MetinKutusu();

    public TahsilatFormu(Uygulama uygulama, MusteriOzeti musteri) : base("Tahsilat al", "Tahsil et")
    {
        _uygulama = uygulama;
        _musteri = musteri;
        _tutar.Value = Math.Max(musteri.Bakiye, 0);
        SatirEkle("Müşteri", Ekran.Etiket(musteri.Ad, kalin: true));
        SatirEkle("Güncel borç", Ekran.Etiket(musteri.Bakiye.ToString(Ekran.ParaBicimi)));
        SatirEkle("Alınan tutar (₺)", _tutar);
        SatirEkle("Açıklama", _aciklama);
    }

    protected override void KaydetIslemi() => _uygulama.Musteriler.TahsilatAl(_musteri.Id, _tutar.Value, _aciklama.Text);
}

/// <summary>Müşterinin borç/alacak dökümü; son sütunda yürüyen bakiye.</summary>
public class EkstreFormu : DokumFormu<EkstreSatiri>
{
    private readonly int _musteriId;

    public EkstreFormu(Uygulama uygulama, MusteriOzeti musteri) : base(uygulama, $"Hesap ekstresi – {musteri.Ad}", "Tahsilatı")
    {
        _musteriId = musteri.Id;
        Gorunum.KolonEkle(nameof(EkstreSatiri.Tarih), "Tarih", 130, Ekran.TarihBicimi);
        Gorunum.KolonEkle(nameof(EkstreSatiri.Aciklama), "Açıklama", 260);
        Gorunum.KolonEkle(nameof(EkstreSatiri.Borc), "Borç", 110, Ekran.ParaBicimi + ";;' '");
        Gorunum.KolonEkle(nameof(EkstreSatiri.Alacak), "Alacak", 110, Ekran.ParaBicimi + ";;' '");
        Gorunum.KolonEkle(nameof(EkstreSatiri.Bakiye), "Bakiye", 110, Ekran.ParaBicimi);
        Gorunum.KolonEkle(nameof(EkstreSatiri.Kullanici), "Kaydeden", 90);
    }

    protected override List<EkstreSatiri> VeriGetir() => Uygulama.Musteriler.Ekstre(_musteriId);
    protected override bool IptalEdilebilir(EkstreSatiri s) => s.IptalEdilebilir;
    protected override void IptalEt(EkstreSatiri s, string neden) => Uygulama.Musteriler.TahsilatIptalEt(s.Id, neden);

    protected override string Aciklama(List<EkstreSatiri> satirlar)
    {
        decimal borc = satirlar.Sum(s => s.Borc), alacak = satirlar.Sum(s => s.Alacak);
        return $"Kalan borç = {borc.ToString(Ekran.ParaBicimi)} borç − {alacak.ToString(Ekran.ParaBicimi)} alacak = {(borc - alacak).ToString(Ekran.ParaBicimi)}";
    }
}
