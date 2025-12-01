using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public class IrsaliyeService : IIrsaliyeService
    {
        private readonly IIrsaliyeRepository _irsaliyeRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IStokHareketRepository _stokHareketRepository;

        public IrsaliyeService(
            IIrsaliyeRepository irsaliyeRepository,
            IBayiStokRepository bayiStokRepository,
            IStokKartiRepository stokKartiRepository,
            IStokHareketRepository stokHareketRepository)
        {
            _irsaliyeRepository = irsaliyeRepository;
            _bayiStokRepository = bayiStokRepository;
            _stokKartiRepository = stokKartiRepository;
            _stokHareketRepository = stokHareketRepository;
        }

        public async Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> GelenIrsaliyeOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar)
        {
            try
            {
                if (detaylar == null || detaylar.Count == 0)
                {
                    return (false, "İrsaliye detayları boş olamaz!", null);
                }

                // İrsaliye oluştur
                irsaliye.IrsaliyeTipi = "GELEN";
                irsaliye.Durum = "BEKLEMEDE";
                var irsaliyeId = await _irsaliyeRepository.IrsaliyeEkleAsync(irsaliye);

                // Detayları ekle
                foreach (var detay in detaylar)
                {
                    detay.IrsaliyeId = irsaliyeId;
                    await _irsaliyeRepository.IrsaliyeDetayEkleAsync(detay);
                }

                return (true, $"Gelen irsaliye başarıyla oluşturuldu. İrsaliye ID: {irsaliyeId}", irsaliyeId);
            }
            catch (Exception ex)
            {
                return (false, $"Hata: {ex.Message}", null);
            }
        }

        public async Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> SevkIrsaliyesiOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar)
        {
            try
            {
                if (detaylar == null || detaylar.Count == 0)
                {
                    return (false, "İrsaliye detayları boş olamaz!", null);
                }

                // Stok kontrolü
                var eksikStoklar = new List<string>();
                
                if (irsaliye.BayiId == 0) // Ana Depo
                {
                    // Ana depo stoğunu kontrol et
                    foreach (var detay in detaylar)
                    {
                        var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(detay.StokKartiId);
                        var mevcutMiktar = stokKarti?.StokMiktari ?? 0;
                        
                        if (mevcutMiktar < detay.Miktar)
                        {
                            eksikStoklar.Add($"{stokKarti?.StokAdi ?? "Bilinmeyen"} (Gerekli: {detay.Miktar}, Mevcut: {mevcutMiktar})");
                        }
                    }
                }
                else // Bayi
                {
                    // Bayi stoklarını kontrol et
                    foreach (var detay in detaylar)
                    {
                        var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(irsaliye.BayiId, detay.StokKartiId);
                        var mevcutMiktar = bayiStok?.Miktar ?? 0;
                        
                        if (mevcutMiktar < detay.Miktar)
                        {
                            var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(detay.StokKartiId);
                            eksikStoklar.Add($"{stokKarti?.StokAdi ?? "Bilinmeyen"} (Gerekli: {detay.Miktar}, Mevcut: {mevcutMiktar})");
                        }
                    }
                }

                if (eksikStoklar.Count > 0)
                {
                    return (false, $"Stokta yeterli ürün bulunmamaktadır.\n\nEksik Ürünler:\n{string.Join("\n", eksikStoklar)}", null);
                }

                // İrsaliye oluştur
                irsaliye.IrsaliyeTipi = "SEVK";
                irsaliye.Durum = "BEKLEMEDE";
                var irsaliyeId = await _irsaliyeRepository.IrsaliyeEkleAsync(irsaliye);

                // Detayları ekle
                foreach (var detay in detaylar)
                {
                    detay.IrsaliyeId = irsaliyeId;
                    await _irsaliyeRepository.IrsaliyeDetayEkleAsync(detay);
                }

                return (true, $"Sevk irsaliyesi başarıyla oluşturuldu. İrsaliye ID: {irsaliyeId}", irsaliyeId);
            }
            catch (Exception ex)
            {
                return (false, $"Hata: {ex.Message}", null);
            }
        }

        public async Task<(bool Basarili, string Mesaj)> IrsaliyeTamamlaAsync(int irsaliyeId, Kullanici currentUser)
        {
            try
            {
                var irsaliye = await _irsaliyeRepository.IrsaliyeIdIleGetirAsync(irsaliyeId);
                
                if (irsaliye == null)
                {
                    return (false, "İrsaliye bulunamadı.");
                }

                if (irsaliye.Durum == "TAMAMLANDI")
                {
                    return (false, "Bu irsaliye zaten tamamlanmış.");
                }

                // Detayları getir
                var detaylar = await _irsaliyeRepository.IrsaliyeDetaylariniGetirAsync(irsaliyeId);

                if (irsaliye.IrsaliyeTipi == "GELEN")
                {
                    // Gelen irsaliye: Bayi stoklarını artır
                    foreach (var detay in detaylar)
                    {
                        await _bayiStokRepository.BayiStokArtirAsync(irsaliye.BayiId, detay.StokKartiId, detay.Miktar);
                        
                        // Loglama
                        if (currentUser.KullaniciAdi != "ovrika")
                        {
                            await _stokHareketRepository.HareketEkleAsync(detay.StokKartiId, currentUser.KullaniciId, "GIRIS", detay.Miktar, $"İrsaliye Tamamlandı: {irsaliye.IrsaliyeNo} (Bayi: {irsaliye.BayiId})");
                        }
                    }
                }
                else if (irsaliye.IrsaliyeTipi == "SEVK")
                {
                    // Sevk irsaliyesi: Bayi stoklarını azalt
                    foreach (var detay in detaylar)
                    {
                        await _bayiStokRepository.BayiStokAzaltAsync(irsaliye.BayiId, detay.StokKartiId, detay.Miktar);

                        // Loglama
                        if (currentUser.KullaniciAdi != "ovrika")
                        {
                            await _stokHareketRepository.HareketEkleAsync(detay.StokKartiId, currentUser.KullaniciId, "CIKIS", detay.Miktar, $"İrsaliye Tamamlandı: {irsaliye.IrsaliyeNo} (Bayi: {irsaliye.BayiId})");
                        }
                    }
                }

                // İrsaliyeyi tamamla
                await _irsaliyeRepository.IrsaliyeTamamlaAsync(irsaliyeId);

                return (true, "İrsaliye başarıyla tamamlandı.");
            }
            catch (Exception ex)
            {
                return (false, $"Hata: {ex.Message}");
            }
        }
    }
}
