using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IStokHareketRepository
    {
        Task HareketEkleAsync(int stokKartiId, int? kullaniciId, string islemTipi, int miktar, string aciklama);
    }
}
