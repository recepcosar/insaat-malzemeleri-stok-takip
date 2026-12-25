using YapiStok.Core.Hatalar;
using YapiStok.Core.Varliklar;

namespace YapiStok.Business;

/// <summary>Programı o an kimin kullandığını tutar. Servisler yetkiyi ve "kim yaptı" bilgisini buradan alır.</summary>
public class Oturum
{
    private Kullanici? _kullanici;

    public Kullanici Kullanici => _kullanici ?? throw new IsKuraliHatasi("Önce giriş yapmalısın.");

    public bool Acik => _kullanici is not null;

    public void Ac(Kullanici kullanici) => _kullanici = kullanici;

    public void Kapat() => _kullanici = null;

    public void YetkiIste(Func<Kullanici, bool> yetki, string islem)
    {
        if (!yetki(Kullanici)) throw new YetkiHatasi(islem);
    }
}
