using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IStokHareketRepository
    {
        Task HareketEkleAsync(int bayiId, int stokKartiId, int hareketTipi, int miktar, int? referansBelgeId = null, string? referansBelgeTipi = null);
    }
}
