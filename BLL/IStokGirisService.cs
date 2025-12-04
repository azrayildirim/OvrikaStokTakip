using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface IStokGirisService
    {
        Task<(bool Basarili, string Mesaj)> StokGirisiYapAsync(int stokKartiId, int miktar, Kullanici currentUser, int? bayiId = null, bool altUrunleriDus = true, int? faturaId = null);
    }
}
