using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface IStokCikisService
    {
        Task<(bool Basarili, string Mesaj)> StokCikisiYapAsync(int stokKartiId, int miktar, Kullanici currentUser, int? bayiId = null, string? aciklama = null);
    }
}



