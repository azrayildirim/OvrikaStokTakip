using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface ICikisIrsaliyeRepository
    {
        Task<int> CikisIrsaliyeEkleAsync(CikisIrsaliye irsaliye);
        Task<CikisIrsaliye?> CikisIrsaliyeIdIleGetirAsync(int irsaliyeId);
        Task<int> CikisIrsaliyeDetayEkleAsync(CikisIrsaliyeDetay detay);
        Task<List<CikisIrsaliyeDetay>> CikisIrsaliyeDetaylariniGetirAsync(int irsaliyeId);
        Task<string> SonrakiCikisIrsaliyeNoGetirAsync();
    }
}



