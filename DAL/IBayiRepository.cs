using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IBayiRepository
    {
        Task<List<Bayi>> TumBayileriGetirAsync();
        Task<Bayi?> BayiIdIleGetirAsync(int bayiId);
        Task<int> BayiEkleAsync(Bayi bayi);
        Task<bool> BayiGuncelleAsync(Bayi bayi);
        Task<bool> BayiSilAsync(int bayiId);
        Task<bool> BayiAktifEtAsync(int bayiId);
    }
}

