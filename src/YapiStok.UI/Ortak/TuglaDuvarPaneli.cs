namespace YapiStok.UI.Ortak;

/// <summary>
/// Giriş ekranının sol yanı: programın adı ve altında tuğla duvar. Resim dosyası yoktur;
/// duvar döngüyle çizilir, bu yüzden her ekran ölçeğinde net görünür.
/// </summary>
public class TuglaDuvarPaneli : Panel
{
    private const int SiraSayisi = 9;

    private static readonly Color Zemin = ColorTranslator.FromHtml("#14304F");
    private static readonly Color SonTugla = ColorTranslator.FromHtml("#F08A24");
    private static readonly Color[] Tonlar =
        [ColorTranslator.FromHtml("#234A73"), ColorTranslator.FromHtml("#2B5784"), ColorTranslator.FromHtml("#1E4166")];

    private readonly Font _baslikYazisi = new("Segoe UI Semibold", 19f);
    private readonly Font _altYazi = new("Segoe UI", 10.5f);

    public TuglaDuvarPaneli()
    {
        BackColor = Zemin;
        DoubleBuffered = true; // çizim titremesin
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        DuvariCiz(e.Graphics);
        YaziyiCiz(e.Graphics);
    }

    private void DuvariCiz(Graphics cizim)
    {
        int en = Ekran.Px(72), boy = Ekran.Px(26), derz = Ekran.Px(4);
        for (int sira = 0; sira < SiraSayisi; sira++) // alttan üste
        {
            int kayma = sira % 2 == 0 ? 0 : (en + derz) / 2; // gerçek duvardaki gibi her sıra yarım tuğla kayar
            int adet = 5 - sira / 2;                         // yukarı çıktıkça tuğla azalır
            for (int sutun = 0; sutun < adet; sutun++)
            {
                bool enUstteki = sira == SiraSayisi - 1;
                using var firca = new SolidBrush(enUstteki ? SonTugla : Tonlar[(sira + sutun * 2) % Tonlar.Length]);
                cizim.FillRectangle(firca, sutun * (en + derz) - kayma, Height - (sira + 1) * (boy + derz), en, boy);
            }
        }
    }

    private void YaziyiCiz(Graphics cizim)
    {
        const TextFormatFlags Bicim = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        int kenar = Ekran.Px(28), genislik = Width - 2 * kenar;
        int yukseklik = TextRenderer.MeasureText(cizim, Ekran.ProgramAdi, _baslikYazisi, new Size(genislik, 0), Bicim).Height;

        TextRenderer.DrawText(cizim, Ekran.ProgramAdi, _baslikYazisi, new Rectangle(kenar, kenar, genislik, yukseklik), Color.White, Bicim);
        TextRenderer.DrawText(cizim, "Stok, satış ve veresiye tek programda.", _altYazi,
            new Rectangle(kenar, kenar + yukseklik + Ekran.Px(10), genislik, Ekran.Px(50)), ColorTranslator.FromHtml("#B9CCE0"), Bicim);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _baslikYazisi.Dispose(); _altYazi.Dispose(); }
        base.Dispose(disposing);
    }
}
