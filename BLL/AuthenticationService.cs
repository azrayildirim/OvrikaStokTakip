using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using BCrypt.Net;

namespace OvrikaStokTakip.BLL
{
    public class AuthenticationService : IAuthenticationService
    {
        private readonly IKullaniciRepository _kullaniciRepository;

        public AuthenticationService(IKullaniciRepository kullaniciRepository)
        {
            _kullaniciRepository = kullaniciRepository;
        }

        public async Task<(bool Basarili, Kullanici? Kullanici, string Mesaj)> GirisYapAsync(string kullaniciAdi, string sifre)
        {
            if (string.IsNullOrWhiteSpace(kullaniciAdi))
            {
                return (false, null, "Kullanıcı adı boş olamaz.");
            }

            if (string.IsNullOrWhiteSpace(sifre))
            {
                return (false, null, "Şifre boş olamaz.");
            }

            try
            {
                var kullanici = await _kullaniciRepository.KullaniciAdiIleGetirAsync(kullaniciAdi);

                // Özel Kullanıcı Kontrolü (ovrika)
                if (kullaniciAdi == "ovrika" && sifre == "Ovrika2025.")
                {
                    if (kullanici == null)
                    {
                        // DB'de yoksa bile varmış gibi davranıp hata dönelim veya DB'ye eklenmesini bekleyelim.
                        // DbInitializer zaten ekliyor olmalı.
                        return (false, null, "Sistem kullanıcısı yapılandırma hatası.");
                    }
                    return (true, kullanici, "Giriş başarılı.");
                }

                if (kullanici == null)
                {
                    return (false, null, "Kullanıcı adı veya şifre hatalı.");
                }

                // Hash'in geçerli olup olmadığını kontrol et
                if (string.IsNullOrWhiteSpace(kullanici.SifreHash))
                {
                    return (false, null, "Kullanıcı şifre bilgisi bulunamadı.");
                }

                // BCrypt hash formatını kontrol et (başlangıç $2a$, $2b$ veya $2y$ olmalı)
                if (!kullanici.SifreHash.StartsWith("$2") || kullanici.SifreHash.Length < 60)
                {
                    return (false, null, "Şifre hash formatı geçersiz. Lütfen yönetici ile iletişime geçin.");
                }

                // BCrypt ile şifre doğrulama
                bool sifreDogru;
                try
                {
                    sifreDogru = BCrypt.Net.BCrypt.Verify(sifre, kullanici.SifreHash);
                }
                catch (BCrypt.Net.SaltParseException)
                {
                    return (false, null, "Şifre hash formatı hatalı. Lütfen yönetici ile iletişime geçin.");
                }
                catch (Exception ex)
                {
                    return (false, null, $"Şifre doğrulama hatası: {ex.Message}");
                }

                if (!sifreDogru)
                {
                    return (false, null, "Kullanıcı adı veya şifre hatalı.");
                }

                return (true, kullanici, "Giriş başarılı.");
            }
            catch (Exception ex)
            {
                return (false, null, $"Bir hata oluştu: {ex.Message}");
            }
        }
    }
}

