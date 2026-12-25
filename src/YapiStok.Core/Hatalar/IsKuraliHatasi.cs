namespace YapiStok.Core.Hatalar;

/// <summary>
/// Kullanıcıya gösterilecek, beklenen hataların atası. Ekranlar bu türü yakalayıp mesajını gösterir;
/// başka bir hata çıkarsa o programlama hatasıdır ve günlüğe yazılır.
/// </summary>
public class IsKuraliHatasi(string mesaj) : Exception(mesaj);

/// <summary>Girilen bilgi hatalı ya da eksik.</summary>
public class DogrulamaHatasi(string mesaj) : IsKuraliHatasi(mesaj);

/// <summary>Kullanıcının bu işe yetkisi yok.</summary>
public class YetkiHatasi(string islem) : IsKuraliHatasi($"Bu işlem için yetkin yok: {islem}.");

/// <summary>İstenen miktar eldeki stoktan fazla.</summary>
public class YetersizStokHatasi(string urunAdi, decimal mevcut, decimal istenen, string birim)
    : IsKuraliHatasi($"{urunAdi} için stok yetersiz. Eldeki: {mevcut:N2} {birim}, istenen: {istenen:N2} {birim}.")
{
    public decimal Mevcut { get; } = mevcut;
    public decimal Istenen { get; } = istenen;
}

/// <summary>Veresiye satış müşterinin risk limitini aşıyor.</summary>
public class RiskLimitiHatasi(string musteriAdi, decimal limit, decimal mevcutBorc, decimal yeniBorc)
    : IsKuraliHatasi($"{musteriAdi} risk limitini aşıyor. Limit: {limit:N2} ₺, mevcut borç: {mevcutBorc:N2} ₺, bu satış: {yeniBorc:N2} ₺.");
