using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface ICikisIrsaliyeService
    {
        Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> CikisIrsaliyesiOlusturAsync(CikisIrsaliye irsaliye, List<CikisIrsaliyeDetay> detaylar);
        Task<(bool Basarili, string Mesaj)> CikisIrsaliyeTamamlaAsync(int irsaliyeId, Kullanici currentUser);
    }
}



