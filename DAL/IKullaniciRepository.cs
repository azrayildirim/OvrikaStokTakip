using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IKullaniciRepository
    {
        Task<Kullanici?> KullaniciAdiIleGetirAsync(string kullaniciAdi);
        Task<List<Kullanici>> TumKullanicilariGetirAsync();
        Task<Kullanici?> KullaniciIdIleGetirAsync(int kullaniciId);
        Task<int> KullaniciEkleAsync(Kullanici kullanici);
        Task<bool> KullaniciGuncelleAsync(Kullanici kullanici);
        Task<bool> KullaniciSilAsync(int kullaniciId);
        Task<bool> KullaniciAktifEtAsync(int kullaniciId);
    }
}
