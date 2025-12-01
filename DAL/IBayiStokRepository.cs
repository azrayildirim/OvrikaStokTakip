using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IBayiStokRepository
    {
        Task<List<BayiStok>> BayiStoklariniGetirAsync(int bayiId);
        Task<BayiStok?> BayiStokGetirAsync(int bayiId, int stokKartiId);
        Task<bool> BayiStokGuncelleAsync(int bayiId, int stokKartiId, int miktar);
        Task<bool> BayiStokArtirAsync(int bayiId, int stokKartiId, int miktar);
        Task<bool> BayiStokAzaltAsync(int bayiId, int stokKartiId, int miktar);
    }
}

