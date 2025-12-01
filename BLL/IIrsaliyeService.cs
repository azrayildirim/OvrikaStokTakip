using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface IIrsaliyeService
    {
        Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> GelenIrsaliyeOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar);
        Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> SevkIrsaliyesiOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar);
        Task<(bool Basarili, string Mesaj)> IrsaliyeTamamlaAsync(int irsaliyeId, Kullanici currentUser);
    }
}

