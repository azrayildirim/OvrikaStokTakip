using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface IAuthenticationService
    {
        Task<(bool Basarili, Kullanici? Kullanici, string Mesaj)> GirisYapAsync(string kullaniciAdi, string sifre);
    }
}

