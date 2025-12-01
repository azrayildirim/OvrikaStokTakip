using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IIrsaliyeRepository
    {
        Task<int> IrsaliyeEkleAsync(Irsaliye irsaliye);
        Task<Irsaliye?> IrsaliyeIdIleGetirAsync(int irsaliyeId);
        Task<List<Irsaliye>> TumIrsaliyeleriGetirAsync();
        Task<List<Irsaliye>> BayiIrsaliyeleriniGetirAsync(int bayiId);
        Task<List<Irsaliye>> IrsaliyeTipiIleGetirAsync(string irsaliyeTipi);
        Task<bool> IrsaliyeGuncelleAsync(Irsaliye irsaliye);
        Task<bool> IrsaliyeTamamlaAsync(int irsaliyeId);
        Task<int> IrsaliyeDetayEkleAsync(IrsaliyeDetay detay);
        Task<List<IrsaliyeDetay>> IrsaliyeDetaylariniGetirAsync(int irsaliyeId);
        Task<bool> IrsaliyeDetaySilAsync(int irsaliyeDetayId);
        Task<string> SonrakiIrsaliyeNoGetirAsync(string irsaliyeTipi);
    }
}
