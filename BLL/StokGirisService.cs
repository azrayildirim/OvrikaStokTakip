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
        private readonly IGirisFaturaRepository _girisFaturaRepository;
        private readonly ILoggerService _logger;

        public StokGirisService(
            IStokKartiRepository stokKartiRepository, 
            IStokHareketRepository stokHareketRepository, 
            IBayiStokRepository bayiStokRepository,
            IGirisFaturaRepository girisFaturaRepository,
            ILoggerService logger)
        {
            _stokKartiRepository = stokKartiRepository;
            _stokHareketRepository = stokHareketRepository;
            _bayiStokRepository = bayiStokRepository;
            _girisFaturaRepository = girisFaturaRepository;
            _logger = logger;
        }

        public async Task<(bool Basarili, string Mesaj)> StokGirisiYapAsync(int stokKartiId, int miktar, Kullanici currentUser, int? bayiId = null, bool altUrunleriDus = true, int? faturaId = null)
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

                // Bayi ID belirleme (null ise Ana Depo = 0)
                int hedefBayiId = bayiId ?? 0;

                // Ana ürün kontrolü (ust_urun_stok_kodu NULL veya boş ise ana ürün)
                if (stokKarti.AnaUrunMu && altUrunleriDus)
                {
                    // Bu ana ürünün alt ürünlerini kontrol et
                    var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(stokKarti.StokKodu).ConfigureAwait(false);
                    
                    if (altUrunler.Count > 0)
                    {
                        // Alt ürünlerin yeterli olup olmadığını kontrol et
                        var eksikUrunler = new List<string>();
                        
                        foreach (var altUrun in altUrunler)
                        {
                            // Gerekli toplam miktar = gerekli_adet * ana_urun_miktar
                            var gerekliToplamMiktar = altUrun.GerekliAdet * miktar;
                            
                            // BayiStok tablosundan mevcut miktarı al
                            var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, altUrun.StokKartiId);
                            var mevcutMiktar = bayiStok?.Miktar ?? 0;
                            
                            if (mevcutMiktar < gerekliToplamMiktar)
                            {
                                eksikUrunler.Add($"{altUrun.StokAdi} (Gerekli: {gerekliToplamMiktar} adet, Mevcut: {mevcutMiktar} adet - Her birim için {altUrun.GerekliAdet} adet)");
                                _logger.LogWarning($"Yetersiz stok tespit edildi - AltÜrün: {altUrun.StokAdi}, Gerekli: {gerekliToplamMiktar}, Mevcut: {mevcutMiktar}");
                            }
                        }
                        
                        if (eksikUrunler.Count > 0)
                        {
                            var errorMsg = $"Ana ürün için yeterli alt ürün bulunmamaktadır.\n\nEksik Ürünler:\n{string.Join("\n", eksikUrunler)}";
                            _logger.LogWarning($"Stok girişi başarısız - Yetersiz alt ürün: {errorMsg}");
                            
                            // Mevcut miktar için BayiStok'tan al
                            var mevcutStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, stokKartiId);
                            throw new YetersizStokException(errorMsg, stokKartiId, miktar, mevcutStok?.Miktar ?? 0);
                        }

                        // Alt ürünlerden stok düş (gerekli_adet kadar)
                        // BayiStokAzaltAsync zaten stok_hareketleri tablosuna kayıt ekliyor, tekrar eklemeye gerek yok
                        foreach (var altUrun in altUrunler)
                        {
                            var dusulecekMiktar = altUrun.GerekliAdet * miktar;
                            await _bayiStokRepository.BayiStokAzaltAsync(hedefBayiId, altUrun.StokKartiId, dusulecekMiktar).ConfigureAwait(false);
                        }
                    }
                }

                // Fatura oluştur veya mevcut faturayı kullan
                int kullanilacakFaturaId;
                string faturaNo;
                
                if (faturaId.HasValue)
                {
                    // Mevcut faturayı kullan
                    kullanilacakFaturaId = faturaId.Value;
                    var mevcutFatura = await _girisFaturaRepository.FaturaIdIleGetirAsync(kullanilacakFaturaId);
                    faturaNo = mevcutFatura?.FaturaNo ?? "Bilinmiyor";
                }
                else
                {
                    // Yeni fatura oluştur
                    faturaNo = await _girisFaturaRepository.YeniFaturaNoOlusturAsync(hedefBayiId);
                    var fatura = new GirisFatura
                    {
                        BayiId = hedefBayiId,
                        FaturaNo = faturaNo,
                        FaturaTarihi = DateTime.Now
                    };
                    
                    kullanilacakFaturaId = await _girisFaturaRepository.FaturaEkleAsync(fatura);
                }

                // Fatura detayı ekle (birim fiyat 0 olarak kaydediliyor, gerekirse UI'dan alınabilir)
                var faturaDetay = new FaturaDetay
                {
                    FaturaId = kullanilacakFaturaId,
                    StokKartiId = stokKartiId,
                    Miktar = miktar,
                    BirimFiyat = 0 // Varsayılan değer, gerekirse parametre olarak eklenebilir
                };
                await _girisFaturaRepository.FaturaDetayEkleAsync(faturaDetay);

                // Stok miktarını BayiStok tablosunda artır
                // BayiStokArtirAsync zaten stok_hareketleri tablosuna kayıt ekliyor, referans belge bilgisi ile
                await _bayiStokRepository.BayiStokArtirAsync(hedefBayiId, stokKartiId, miktar, kullanilacakFaturaId, "FATURA").ConfigureAwait(false);

                // Güncel stok miktarını al
                var guncelStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, stokKartiId);
                var yeniMiktar = guncelStok?.Miktar ?? miktar;

                var successMsg = $"Stok girişi başarıyla yapıldı. Fatura No: {faturaNo}, Yeni stok miktarı: {yeniMiktar}";
                _logger.LogInformation($"Stok girişi tamamlandı - StokKartiId: {stokKartiId}, FaturaId: {kullanilacakFaturaId}, Yeni Miktar: {yeniMiktar}");
                return (true, successMsg);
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
