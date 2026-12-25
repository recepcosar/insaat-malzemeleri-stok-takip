using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Raporlar;

/// <summary>Satış fişi (XtraReport). Yazdırılabilir, PDF/Excel olarak kaydedilebilir.</summary>
public class SatisFisiRaporu : TemelRapor
{
    public SatisFisiRaporu(Satis satis) : base("SATIŞ FİŞİ")
    {
        Yazi(Ust, $"Fiş no: {satis.FisNo}", 0, 110, 950);
        Yazi(Ust, $"Tarih: {satis.Tarih:dd.MM.yyyy HH:mm}", 950, 110, 950, saga: true);
        Yazi(Ust, $"Müşteri: {satis.Musteri?.Ad ?? "Peşin müşteri"}", 0, 165, 950);
        Yazi(Ust, $"Ödeme: {satis.OdemeTuru.Metin()}", 950, 165, 950, saga: true);
        if (satis.Durum == SatisDurumu.IptalEdildi)
            Yazi(Ust, $"İPTAL EDİLDİ – {satis.IptalZamani:dd.MM.yyyy HH:mm}, {satis.IptalEden}: {satis.IptalNedeni}", 0, 220, Genislik, kalin: true)
                .ForeColor = Color.Firebrick;

        const float baslikY = 290;
        Ust.HeightF = baslikY + SatirYuksekligi;
        Sutun(Ust, baslikY, "Ürün", "Ad", 0, 800);
        Sutun(Ust, baslikY, "Miktar", "Miktar", 800, 420);
        Sutun(Ust, baslikY, "Birim fiyat", "BirimFiyat", 1220, 330);
        Sutun(Ust, baslikY, "Tutar", "Tutar", 1550, 350, Ekran.ParaBicimi);

        DataSource = satis.Satirlar.Select(s => new
        {
            s.Urun!.Ad,
            Miktar = MiktarMetni(s),
            BirimFiyat = $"{s.BirimFiyat.ToString(Ekran.ParaBicimi)} / {s.Urun.AnaBirim}",
            s.Tutar
        }).ToList();

        decimal kdv = satis.Satirlar.Sum(s => s.KdvTutari);
        Yazi(Alt, "KDV hariç toplam", 1050, 30, 500, saga: true);
        Yazi(Alt, (satis.ToplamTutar - kdv).ToString(Ekran.ParaBicimi), 1550, 30, 350, saga: true);
        Yazi(Alt, "KDV", 1050, 90, 500, saga: true);
        Yazi(Alt, kdv.ToString(Ekran.ParaBicimi), 1550, 90, 350, saga: true);
        Yazi(Alt, "GENEL TOPLAM", 1050, 150, 500, 80, 12, kalin: true, saga: true);
        Yazi(Alt, satis.ToplamTutar.ToString(Ekran.ParaBicimi), 1550, 150, 350, 80, 12, kalin: true, saga: true);
        Yazi(Alt, "Bilgi fişidir, mali değeri yoktur. Okul projesi çıktısıdır.", 0, 270, Genislik, 50, 8);
    }

    /// <summary>"40 torba" ya da birim çevrildiyse "20 m² (14 kutu)".</summary>
    private static string MiktarMetni(SatisSatiri s)
    {
        string metin = $"{s.Miktar.ToString(Ekran.MiktarBicimi)} {s.Birim}";
        return s.Birim == s.Urun!.AnaBirim ? metin : $"{metin} ({s.AnaMiktar.ToString(Ekran.MiktarBicimi)} {s.Urun.AnaBirim})";
    }
}
