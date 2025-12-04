using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public class CikisIrsaliyeService : ICikisIrsaliyeService
    {
        private readonly ICikisIrsaliyeRepository _cikisIrsaliyeRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly IStokKartiRepository _stokKartiRepository;

        public CikisIrsaliyeService(
            ICikisIrsaliyeRepository cikisIrsaliyeRepository,
            IBayiStokRepository bayiStokRepository,
            IStokKartiRepository stokKartiRepository)
        {
            _cikisIrsaliyeRepository = cikisIrsaliyeRepository;
            _bayiStokRepository = bayiStokRepository;
            _stokKartiRepository = stokKartiRepository;
        }

        public async Task<(bool Basarili, string Mesaj, int? IrsaliyeId)> CikisIrsaliyesiOlusturAsync(CikisIrsaliye irsaliye, List<CikisIrsaliyeDetay> detaylar)
        {
            try
            {
                if (detaylar == null || detaylar.Count == 0)
                {
                    return (false, "İrsaliye detayları boş olamaz!", null);
                }

                // Stok kontrolü
                var eksikStoklar = new List<string>();
                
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

                if (eksikStoklar.Count > 0)
                {
                    return (false, $"Stokta yeterli ürün bulunmamaktadır.\n\nEksik Ürünler:\n{string.Join("\n", eksikStoklar)}", null);
                }

                // Çıkış irsaliyesi oluştur
                var irsaliyeId = await _cikisIrsaliyeRepository.CikisIrsaliyeEkleAsync(irsaliye);

                // Detayları ekle
                foreach (var detay in detaylar)
                {
                    detay.IrsaliyeId = irsaliyeId;
                    await _cikisIrsaliyeRepository.CikisIrsaliyeDetayEkleAsync(detay);
                }

                return (true, $"Çıkış irsaliyesi başarıyla oluşturuldu. İrsaliye ID: {irsaliyeId}", irsaliyeId);
            }
            catch (Exception ex)
            {
                return (false, $"Hata: {ex.Message}", null);
            }
        }

        public async Task<(bool Basarili, string Mesaj)> CikisIrsaliyeTamamlaAsync(int irsaliyeId, Kullanici currentUser)
        {
            try
            {
                var irsaliye = await _cikisIrsaliyeRepository.CikisIrsaliyeIdIleGetirAsync(irsaliyeId);
                
                if (irsaliye == null)
                {
                    return (false, "İrsaliye bulunamadı.");
                }

                // Detayları getir
                var detaylar = await _cikisIrsaliyeRepository.CikisIrsaliyeDetaylariniGetirAsync(irsaliyeId);

                // Çıkış irsaliyesi: Bayi stoklarını azalt
                // BayiStokAzaltAsync zaten stok_hareketleri tablosuna kayıt ekliyor
                foreach (var detay in detaylar)
                {
                    await _bayiStokRepository.BayiStokAzaltAsync(irsaliye.BayiId, detay.StokKartiId, detay.Miktar, irsaliyeId, "CIKIS_IRSALIYE");
                }

                return (true, "Çıkış irsaliyesi başarıyla tamamlandı.");
            }
            catch (Exception ex)
            {
                return (false, $"Hata: {ex.Message}");
            }
        }
    }
}



