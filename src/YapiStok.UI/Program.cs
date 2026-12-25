using System.Globalization;
using DevExpress.XtraEditors;
using YapiStok.UI.Formlar;
using YapiStok.UI.Ortak;

namespace YapiStok.UI;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        GorunumuHazirla();

        // Hiçbir yerde yakalanmayan hata programı kapatmasın: kullanıcıya anlaşılır mesaj, dosyaya ayrıntı.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Ekran.BeklenmeyenHata(e.Exception);

        try
        {
            var ayarlar = Ayarlar.Oku();
            Temalar.Uygula(ayarlar.Tema);
            Calistir(new Uygulama(ayarlar.VeritabaniYolu()));
        }
        catch (Exception hata)
        {
            Ekran.BeklenmeyenHata(hata);
        }
    }

    public static void GorunumuHazirla()
    {
        var turkce = CultureInfo.GetCultureInfo("tr-TR"); // 1.250,50 ve GG.AA.YYYY
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = turkce;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = turkce;

        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 10.5f);
        Temalar.Uygula(Temalar.Varsayilan);
        Turkce.Uygula();
    }

    private static void Calistir(Uygulama uygulama)
    {
        if (uygulama.Kullanicilar.IlkKurulumGerekli())
        {
            using var kurulum = new IlkKurulumFormu(uygulama);
            if (kurulum.ShowDialog() != DialogResult.OK) return;
        }

        while (true) // "Çıkış yap" denirse giriş ekranına dönülür
        {
            using (var giris = new GirisFormu(uygulama))
                if (giris.ShowDialog() != DialogResult.OK) return;

            using var ana = new AnaForm(uygulama);
            Application.Run(ana);
            if (!ana.OturumKapatildi) return;
            uygulama.Oturum.Kapat();
        }
    }
}
