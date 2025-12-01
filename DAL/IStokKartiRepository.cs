using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IStokKartiRepository
    {
        Task<int> StokKartiEkleAsync(StokKarti stokKarti);
        Task<List<StokKarti>> TumStokKartlariniGetirAsync();
        Task<StokKarti?> StokKartiIdIleGetirAsync(int stokKartiId);
        Task<StokKarti?> StokKoduIleGetirAsync(string stokKodu);
        Task<StokKarti?> BarkodIleGetirAsync(string barkod);
        Task<bool> StokKartiGuncelleAsync(StokKarti stokKarti);
        Task<bool> StokKartiSilAsync(int stokKartiId);
        Task<List<StokKarti>> AnaUrunleriGetirAsync(); // Ana ürünleri getir (ust_urun_stok_kodu NULL olanlar)
        Task<List<StokKarti>> AltUrunleriGetirAsync(string ustUrunStokKodu); // Belirli bir ana ürünün alt ürünlerini getir
    }
}
