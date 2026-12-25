using YapiStok.Business.Modeller;
using YapiStok.Core.Varliklar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI.Raporlar;

/// <summary>Satış fişi (XtraReport). Yazdırılabilir, PDF/Excel olarak kaydedilebilir.</summary>
public class SatisFisiRaporu : TemelRapor
{
    public SatisFisiRaporu(Satis satis) : base("SATIŞ FİŞİ")
    {
        Yazi(Ust, $"Fiş no: {satis.FisNo}", 0, 45, 370);
        Yazi(Ust, $"Tarih: {satis.Tarih:dd.MM.yyyy HH:mm}", 370, 45, 370, saga: true);
        Yazi(Ust, $"Müşteri: {satis.Musteri?.Ad ?? "Peşin müşteri"}", 0, 67, 370);
        Yazi(Ust, $"Ödeme: {satis.OdemeTuru.Metin()}", 370, 67, 370, saga: true);
        if (satis.Durum == SatisDurumu.IptalEdildi)
            Yazi(Ust, $"İPTAL EDİLDİ – {satis.IptalZamani:dd.MM.yyyy HH:mm}, {satis.IptalEden}: {satis.IptalNedeni}", 0, 90, Genislik, kalin: true)
                .ForeColor = Color.Firebrick;

        const float baslikY = 118;
        Ust.HeightF = baslikY + SatirYuksekligi;
        Sutun(Ust, baslikY, "Ürün", "Ad", 0, 300);
        Sutun(Ust, baslikY, "Miktar", "Miktar", 300, 170);
        Sutun(Ust, baslikY, "Birim fiyat", "BirimFiyat", 470, 140);
        Sutun(Ust, baslikY, "Tutar", "Tutar", 610, 130, Ekran.ParaBicimi);

        DataSource = satis.Satirlar.Select(s => new
        {
            Ad = s.UrunAdi,
            Miktar = MiktarMetni(s),
            BirimFiyat = $"{s.BirimFiyat.ToString(Ekran.ParaBicimi)} / {s.Urun!.AnaBirim}",
            s.Tutar
        }).ToList();

        decimal kdv = satis.Satirlar.Sum(s => s.KdvTutari);
        Yazi(Alt, "KDV hariç toplam", 410, 12, 200, saga: true);
        Yazi(Alt, (satis.ToplamTutar - kdv).ToString(Ekran.ParaBicimi), 610, 12, 130, saga: true);
        Yazi(Alt, "KDV", 410, 36, 200, saga: true);
        Yazi(Alt, kdv.ToString(Ekran.ParaBicimi), 610, 36, 130, saga: true);
        Yazi(Alt, "GENEL TOPLAM", 410, 62, 200, 32, 12, kalin: true, saga: true);
        Yazi(Alt, satis.ToplamTutar.ToString(Ekran.ParaBicimi), 610, 62, 130, 32, 12, kalin: true, saga: true);
        Yazi(Alt, $"{Ekran.ProgramAdi} – okul projesi çıktısıdır, mali değeri yoktur.", 0, 110, Genislik, 20, 8);
    }

    /// <summary>"40 torba" ya da birim çevrildiyse "20 m² (14 kutu)".</summary>
    private static string MiktarMetni(SatisSatiri s)
    {
        string metin = $"{s.Miktar.ToString(Ekran.MiktarBicimi)} {s.Birim}";
        return s.Birim == s.Urun!.AnaBirim ? metin : $"{metin} ({s.AnaMiktar.ToString(Ekran.MiktarBicimi)} {s.Urun.AnaBirim})";
    }
}
