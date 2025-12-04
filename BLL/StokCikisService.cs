using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Exceptions;
using OvrikaStokTakip.Models;
using OvrikaStokTakip.Services;

namespace OvrikaStokTakip.BLL
{
    public class StokCikisService : IStokCikisService
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly ILoggerService _logger;

        public StokCikisService(
            IStokKartiRepository stokKartiRepository,
            IBayiStokRepository bayiStokRepository,
            ILoggerService logger)
        {
            _stokKartiRepository = stokKartiRepository;
            _bayiStokRepository = bayiStokRepository;
            _logger = logger;
        }

        public async Task<(bool Basarili, string Mesaj)> StokCikisiYapAsync(int stokKartiId, int miktar, Kullanici currentUser, int? bayiId = null, string? aciklama = null)
        {
            // Validation
            if (miktar <= 0)
            {
                var errorMsg = "Miktar 0'dan büyük olmalıdır.";
                _logger.LogWarning($"Stok çıkışı başarısız: {errorMsg} - StokKartiId: {stokKartiId}, Miktar: {miktar}");
                return (false, errorMsg);
            }

            try
            {
                _logger.LogInformation($"Stok çıkışı başlatıldı - StokKartiId: {stokKartiId}, Miktar: {miktar}, BayiId: {bayiId}");

                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId).ConfigureAwait(false);
                
                if (stokKarti == null)
                {
                    var errorMsg = $"Stok kartı bulunamadı. ID: {stokKartiId}";
                    _logger.LogWarning(errorMsg);
                    return (false, errorMsg);
                }

                // Bayi ID belirleme (null ise Ana Depo = 0)
                int hedefBayiId = bayiId ?? 0;

                // Stok kontrolü - yeterli stok var mı?
                var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, stokKartiId);
                var mevcutMiktar = bayiStok?.Miktar ?? 0;

                if (mevcutMiktar < miktar)
                {
                    var errorMsg = $"Stokta yeterli ürün bulunmamaktadır. Mevcut: {mevcutMiktar} adet, İstenen: {miktar} adet";
                    _logger.LogWarning($"Stok çıkışı başarısız - Yetersiz stok: {errorMsg}");
                    throw new YetersizStokException(errorMsg, stokKartiId, miktar, mevcutMiktar);
                }

                // Stok çıkışı yap - BayiStokAzaltAsync zaten stok_hareketleri tablosuna kayıt ekliyor
                await _bayiStokRepository.BayiStokAzaltAsync(hedefBayiId, stokKartiId, miktar, null, "MANUEL_CIKIS").ConfigureAwait(false);

                // Güncel stok miktarını al
                var guncelStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, stokKartiId);
                var yeniMiktar = guncelStok?.Miktar ?? 0;

                var successMsg = $"Stok çıkışı başarıyla yapıldı. Kalan stok miktarı: {yeniMiktar}";
                if (!string.IsNullOrEmpty(aciklama))
                {
                    successMsg += $"\nAçıklama: {aciklama}";
                }
                
                _logger.LogInformation($"Stok çıkışı tamamlandı - StokKartiId: {stokKartiId}, Çıkan Miktar: {miktar}, Kalan Miktar: {yeniMiktar}");
                return (true, successMsg);
            }
            catch (StokTakipException ex)
            {
                _logger.LogError($"StokTakipException: {ex.Message}", ex);
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                var errorMsg = "Stok çıkışı sırasında beklenmeyen bir hata oluştu.";
                _logger.LogError($"{errorMsg} - StokKartiId: {stokKartiId}, Miktar: {miktar}", ex);
                return (false, $"{errorMsg} Detay: {ex.Message}");
            }
        }
    }
}



