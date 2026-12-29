using DevExpress.Images;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using YapiStok.Core.Hatalar;

namespace YapiStok.UI.Ortak;

/// <summary>Bütün ekranların kullandığı küçük yardımcılar: mesajlar, düğmeler, hata yakalama.</summary>
public static class Ekran
{
    /// <summary>Pencere başlıklarında ve fişte görünen ad. Projenin koddaki kısa adı YapiStok'tur.</summary>
    public const string ProgramAdi = "İnşaat Malzemeleri Stok Takip Otomasyonu";

    public const string ParaBicimi = "#,##0.00 ₺";
    public const string MiktarBicimi = "#,##0.##";
    public const string TarihBicimi = "dd.MM.yyyy HH:mm";

    private static readonly float Olcek = OlcekBul();

    private static float OlcekBul()
    {
        using var g = Graphics.FromHwnd(IntPtr.Zero);
        return g.DpiX / 96f;
    }

    /// <summary>Windows ekran ölçeği (%125, %150) ne olursa olsun aynı büyüklükte görünen ölçü.</summary>
    public static int Px(int deger) => (int)Math.Round(deger * Olcek);

    public static SvgImage? Simge(string ad) => ImageResourceCache.Default.GetSvgImage($"svgimages/{ad}.svg");

    /// <summary>
    /// Formların servis çağırdığı tek kapı. İş kuralı hatasını (stok yetersiz, limit aşıldı…) uyarı olarak gösterir;
    /// beklenmeyen hatayı ayrı ele alır. İşlem başarılıysa true döner.
    /// <paramref name="uyariGoster"/> verilirse uyarı kutu açılmadan orada gösterilir (giriş ekranı böyle kullanır).
    /// </summary>
    public static bool Dene(Action islem, Action<string>? uyariGoster = null)
    {
        try
        {
            Cursor.Current = Cursors.WaitCursor;
            islem();
            return true;
        }
        catch (IsKuraliHatasi hata)
        {
            if (uyariGoster is not null) uyariGoster(hata.Message);
            else XtraMessageBox.Show(hata.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception hata)
        {
            BeklenmeyenHata(hata);
        }
        finally
        {
            Cursor.Current = Cursors.Default;
        }
        return false;
    }

    public static void BeklenmeyenHata(Exception hata)
    {
        string dosya = Path.Combine(AppContext.BaseDirectory, "hatalar.log");
        try { File.AppendAllText(dosya, $"{DateTime.Now:dd.MM.yyyy HH:mm:ss} {hata}{Environment.NewLine}{Environment.NewLine}"); }
        catch (IOException) { /* günlük yazılamadıysa bile kullanıcı mesajı görmeli */ }
        XtraMessageBox.Show($"Beklenmeyen bir hata oluştu, son işlem kaydedilmedi.\n\n{hata.Message}\n\nAyrıntı: hatalar.log",
            "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void Bilgi(string mesaj)
        => XtraMessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Onayla(string soru)
        => XtraMessageBox.Show(soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    /// <summary>Tek satırlık metin sorar. Vazgeçilirse null döner; boş bırakılırsa "" döner ve uyarıyı iş kuralı verir.</summary>
    public static string? MetinSor(string baslik, string soru, string ilkDeger = "")
        => XtraInputBox.Show(soru, baslik, ilkDeger);

    public static SimpleButton Dugme(string metin, string simge, Action tikla)
    {
        var dugme = new SimpleButton
        {
            Text = metin,
            AutoSize = true,
            MinimumSize = new Size(0, Px(42)),
            Padding = new Padding(Px(8), 0, Px(8), 0),
            Margin = new Padding(0, 0, Px(8), Px(8))
        };
        dugme.ImageOptions.SvgImage = Simge(simge);
        dugme.ImageOptions.SvgImageSize = new Size(Px(20), Px(20));
        dugme.Click += (_, _) => tikla();
        return dugme;
    }

    public static LabelControl Etiket(string metin, float punto = 10.5f, bool kalin = false) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI", punto, kalin ? FontStyle.Bold : FontStyle.Regular),
        Margin = new Padding(0, 0, Px(8), Px(8))
    };
}
