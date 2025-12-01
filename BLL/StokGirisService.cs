using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Exceptions;
using OvrikaStokTakip.Models;
using OvrikaStokTakip.Services;

namespace OvrikaStokTakip.BLL
{
    public class StokGirisService : IStokGirisService
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IStokHareketRepository _stokHareketRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly ILoggerService _logger;

        public StokGirisService(
            IStokKartiRepository stokKartiRepository, 
            IStokHareketRepository stokHareketRepository, 
            IBayiStokRepository bayiStokRepository,
            ILoggerService logger)
        {
            _stokKartiRepository = stokKartiRepository;
            _stokHareketRepository = stokHareketRepository;
            _bayiStokRepository = bayiStokRepository;
            _logger = logger;
        }

        public async Task<(bool Basarili, string Mesaj)> StokGirisiYapAsync(int stokKartiId, int miktar, Kullanici currentUser, int? bayiId = null, bool altUrunleriDus = true)
        {
            // Validation
            if (miktar <= 0)
            {
                var errorMsg = "Miktar 0'dan büyük olmalıdır.";
                _logger.LogWarning($"Stok girişi başarısız: {errorMsg} - StokKartiId: {stokKartiId}, Miktar: {miktar}");
                return (false, errorMsg);
            }

            try
            {
                _logger.LogInformation($"Stok girişi başlatıldı - StokKartiId: {stokKartiId}, Miktar: {miktar}, BayiId: {bayiId}, AltUrunleriDus: {altUrunleriDus}");

                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId).ConfigureAwait(false);
                
                if (stokKarti == null)
                {
                    var errorMsg = $"Stok kartı bulunamadı. ID: {stokKartiId}";
                    _logger.LogWarning(errorMsg);
                    return (false, errorMsg);
                }

                // Bayi seçimi varsa
                if (bayiId.HasValue)
                {
                    // 1. Bayi stokunu artır
                    await _bayiStokRepository.BayiStokArtirAsync(bayiId.Value, stokKartiId, miktar).ConfigureAwait(false);

                    // 2. Stok kartını bayiye bağla (Eğer henüz bir bayiye bağlı değilse)
                    if (stokKarti.BayiId == null)
                    {
                        stokKarti.BayiId = bayiId.Value;
                        await _stokKartiRepository.StokKartiGuncelleAsync(stokKarti).ConfigureAwait(false);
                    }

                    // 3. Loglama (Bayi Stok Girişi)
                    if (currentUser.KullaniciAdi != "ovrika")
                    {
                        await _stokHareketRepository.HareketEkleAsync(stokKarti.StokKartiId, currentUser.KullaniciId, "GIRIS", miktar, $"Bayi Stok Girişi (Bayi ID: {bayiId})").ConfigureAwait(false);
                    }

                    var bayiSuccessMsg = $"Ürün başarıyla bayiye eklendi. (Bayi ID: {bayiId})";
                    _logger.LogInformation($"Bayi stok girişi tamamlandı - StokKartiId: {stokKartiId}, BayiId: {bayiId}, Miktar: {miktar}");
                    return (true, bayiSuccessMsg);
                }

                // Ana ürün kontrolü (ust_urun_stok_kodu NULL veya boş ise ana ürün)
                if (stokKarti.AnaUrunMu && altUrunleriDus)
                {
                    // Bu ana ürünün alt ürünlerini kontrol et
                    var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(stokKarti.StokKodu).ConfigureAwait(false);
                    
                    if (altUrunler.Count == 0)
                    {
                        // Alt ürün yoksa direkt stok artır
                        stokKarti.StokMiktari += miktar;
                        await _stokKartiRepository.StokKartiGuncelleAsync(stokKarti).ConfigureAwait(false);
                        
                        // Loglama
                        if (currentUser.KullaniciAdi != "ovrika")
                        {
                            await _stokHareketRepository.HareketEkleAsync(stokKarti.StokKartiId, currentUser.KullaniciId, "GIRIS", miktar, "Stok Girişi (Ana Ürün)").ConfigureAwait(false);
                        }

                        var successMsg = $"Stok girişi başarıyla yapıldı. Yeni stok miktarı: {stokKarti.StokMiktari}";
                        _logger.LogInformation($"Ana ürün stok girişi tamamlandı - StokKartiId: {stokKartiId}, Yeni Miktar: {stokKarti.StokMiktari}");
                        return (true, successMsg);
                    }

                    // Alt ürünlerin yeterli olup olmadığını kontrol et
                    var eksikUrunler = new List<string>();
                    
                    foreach (var altUrun in altUrunler)
                    {
                        // Gerekli toplam miktar = gerekli_adet * ana_urun_miktar
                        var gerekliToplamMiktar = altUrun.GerekliAdet * miktar;
                        
                    if (altUrun.StokMiktari < gerekliToplamMiktar)
                    {
                        eksikUrunler.Add($"{altUrun.StokAdi} (Gerekli: {gerekliToplamMiktar} adet, Mevcut: {altUrun.StokMiktari} adet - Her birim için {altUrun.GerekliAdet} adet)");
                        _logger.LogWarning($"Yetersiz stok tespit edildi - AltÜrün: {altUrun.StokAdi}, Gerekli: {gerekliToplamMiktar}, Mevcut: {altUrun.StokMiktari}");
                    }
                    }
                    
                    if (eksikUrunler.Count > 0)
                    {
                        var errorMsg = $"Ana ürün için yeterli alt ürün bulunmamaktadır.\n\nEksik Ürünler:\n{string.Join("\n", eksikUrunler)}";
                        _logger.LogWarning($"Stok girişi başarısız - Yetersiz alt ürün: {errorMsg}");
                        throw new YetersizStokException(errorMsg, stokKartiId, miktar, stokKarti.StokMiktari);
                    }

                    // Alt ürünlerden stok düş (gerekli_adet kadar)
                    foreach (var altUrun in altUrunler)
                    {
                        var dusulecekMiktar = altUrun.GerekliAdet * miktar;
                        altUrun.StokMiktari -= dusulecekMiktar;
                        
                        if (altUrun.StokMiktari < 0)
                        {
                            altUrun.StokMiktari = 0;
                        }
                        
                        await _stokKartiRepository.StokKartiGuncelleAsync(altUrun).ConfigureAwait(false);

                        // Loglama (Alt ürün düşüşü)
                        if (currentUser.KullaniciAdi != "ovrika")
                        {
                            await _stokHareketRepository.HareketEkleAsync(altUrun.StokKartiId, currentUser.KullaniciId, "CIKIS", dusulecekMiktar, $"Ana Ürün Üretimi İçin Düşüş: {stokKarti.StokAdi}").ConfigureAwait(false);
                        }
                    }
                }

                // Ana ürün stok miktarını artır
                stokKarti.StokMiktari += miktar;
                await _stokKartiRepository.StokKartiGuncelleAsync(stokKarti).ConfigureAwait(false);

                // Loglama
                if (currentUser.KullaniciAdi != "ovrika")
                {
                    await _stokHareketRepository.HareketEkleAsync(stokKarti.StokKartiId, currentUser.KullaniciId, "GIRIS", miktar, "Stok Girişi").ConfigureAwait(false);
                }

                var successMsg2 = $"Stok girişi başarıyla yapıldı. Yeni stok miktarı: {stokKarti.StokMiktari}";
                _logger.LogInformation($"Stok girişi tamamlandı - StokKartiId: {stokKartiId}, Yeni Miktar: {stokKarti.StokMiktari}");
                return (true, successMsg2);
            }
            catch (StokTakipException ex)
            {
                _logger.LogError($"StokTakipException: {ex.Message}", ex);
                return (false, ex.Message);
            }
            catch (Exception ex)
            {
                var errorMsg = "Stok girişi sırasında beklenmeyen bir hata oluştu.";
                _logger.LogError($"{errorMsg} - StokKartiId: {stokKartiId}, Miktar: {miktar}", ex);
                return (false, $"{errorMsg} Detay: {ex.Message}");
            }
        }
    }
}
