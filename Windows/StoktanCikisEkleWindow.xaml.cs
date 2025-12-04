using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StoktanCikisEkleWindow : Window
    {
        private readonly List<BarcodeData> _barcodeList;
        private readonly StokAlimService _stokAlimService;
        private readonly ICikisIrsaliyeService _cikisIrsaliyeService;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly ICikisIrsaliyeRepository _cikisIrsaliyeRepository;
        private readonly Kullanici _currentUser;
        private readonly int? _bayiId;
        private StokAlimAnalizSonucu _analizSonucu;
        
        // İşlenen barkodları dışarıdan erişilebilir yap
        public HashSet<string> ProcessedBarcodes { get; private set; } = new();

        public StoktanCikisEkleWindow(List<BarcodeData> barcodeList, Kullanici currentUser, int? bayiId = null)
        {
            InitializeComponent();
            _barcodeList = barcodeList;
            _currentUser = currentUser;
            _bayiId = bayiId;

            // Manual Dependency Injection
            var stokKartiRepository = new StokKartiRepository();
            var bayiStokRepository = new BayiStokRepository();
            var cikisIrsaliyeRepository = new CikisIrsaliyeRepository();
            
            _stokAlimService = new StokAlimService(stokKartiRepository);
            _cikisIrsaliyeService = new CikisIrsaliyeService(cikisIrsaliyeRepository, bayiStokRepository, stokKartiRepository);
            _bayiStokRepository = bayiStokRepository;
            _stokKartiRepository = stokKartiRepository;
            _cikisIrsaliyeRepository = cikisIrsaliyeRepository;

            Loaded += StoktanCikisEkleWindow_Loaded;
        }

        private async void StoktanCikisEkleWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await AnalyzeAndRefreshAsync();
        }

        private async System.Threading.Tasks.Task AnalyzeAndRefreshAsync()
        {
            try
            {
                var barcodes = _barcodeList.Select(b => b.Barcode).ToList();
                _analizSonucu = await _stokAlimService.AnalyzeBarcodesAsync(barcodes);

                // Bilinmeyen barkodları tespit et
                var knownBarcodes = new HashSet<string>();
                
                foreach (var item in _analizSonucu.TamamlananUrunler)
                    if (item.KullanilanBarkodlar != null)
                        foreach (var b in item.KullanilanBarkodlar) knownBarcodes.Add(b);
                    
                foreach (var item in _analizSonucu.BasitUrunler)
                    if (item.KullanilanBarkodlar != null)
                        foreach (var b in item.KullanilanBarkodlar) knownBarcodes.Add(b);

                foreach (var item in _analizSonucu.EksikParcalar)
                {
                    if (!string.IsNullOrEmpty(item.Parca.Barkod))
                        knownBarcodes.Add(item.Parca.Barkod);
                }

                var unknownBarcodes = barcodes.Where(b => !knownBarcodes.Contains(b)).Distinct().ToList();

                if (unknownBarcodes.Count > 0)
                {
                    var result = MessageBox.Show($"{unknownBarcodes.Count} adet bilinmeyen barkod tespit edildi.\nBunlar için stok kartı oluşturmak ister misiniz?", 
                        "Bilinmeyen Barkodlar", MessageBoxButton.YesNo, MessageBoxImage.Question);

                    if (result == MessageBoxResult.Yes)
                    {
                        foreach (var unknownBarcode in unknownBarcodes)
                        {
                            var stokKartiWindow = new StokKartiWindow(unknownBarcode);
                            stokKartiWindow.Owner = this;
                            stokKartiWindow.ShowDialog();
                        }
                        
                        await AnalyzeAndRefreshAsync();
                        return;
                    }
                }

                // Stok kontrolü yap
                int hedefBayiId = _bayiId ?? 0;
                var readyProducts = new List<AnalizUrunItem>();
                readyProducts.AddRange(_analizSonucu.TamamlananUrunler);
                readyProducts.AddRange(_analizSonucu.BasitUrunler);

                // Her ürün için stok kontrolü yap
                var yetersizStokluUrunler = new List<AnalizUrunItem>();
                foreach (var item in readyProducts)
                {
                    var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, item.StokKarti.StokKartiId);
                    var mevcutMiktar = bayiStok?.Miktar ?? 0;
                    
                    if (mevcutMiktar < item.Adet)
                    {
                        yetersizStokluUrunler.Add(item);
                    }
                }

                if (yetersizStokluUrunler.Count > 0)
                {
                    var yetersizListe = string.Join("\n", yetersizStokluUrunler.Select(x => 
                    {
                        var bayiStok = _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, x.StokKarti.StokKartiId).Result;
                        var mevcut = bayiStok?.Miktar ?? 0;
                        return $"{x.StokKarti.StokAdi} (Mevcut: {mevcut}, İstenen: {x.Adet})";
                    }));
                    
                    MessageBox.Show($"Aşağıdaki ürünlerde yetersiz stok bulunmaktadır:\n\n{yetersizListe}", 
                        "Yetersiz Stok", MessageBoxButton.OK, MessageBoxImage.Warning);
                    
                    // Yetersiz stoklu ürünleri listeden çıkar
                    readyProducts = readyProducts.Except(yetersizStokluUrunler).ToList();
                }

                ReadyProductsGrid.ItemsSource = readyProducts;
                IncompletePartsGrid.ItemsSource = _analizSonucu.EksikParcalar;

                if (readyProducts.Count == 0)
                {
                    AddButton.IsEnabled = false;
                    if (_analizSonucu.EksikParcalar.Count == 0)
                    {
                        MessageBox.Show("Çıkarılabilecek tam bir ürün veya basit ürün bulunamadı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                else
                {
                    AddButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Analiz sırasında hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void AddButton_Click(object sender, RoutedEventArgs e)
        {
            var itemsToAdd = ReadyProductsGrid.ItemsSource as List<AnalizUrunItem>;
            if (itemsToAdd == null || itemsToAdd.Count == 0) return;

            AddButton.IsEnabled = false;

            int successCount = 0;
            var failedItems = new List<(AnalizUrunItem Item, string ErrorMessage)>();
            ProcessedBarcodes.Clear();
            
            var islenenStokKartiIdler = new HashSet<int>();

            int hedefBayiId = _bayiId ?? 0;
            
            try
            {
                // İrsaliye numarası oluştur
                var irsaliyeNo = await _cikisIrsaliyeRepository.SonrakiCikisIrsaliyeNoGetirAsync();
                
                var irsaliye = new CikisIrsaliye
                {
                    IrsaliyeNo = irsaliyeNo,
                    BayiId = hedefBayiId,
                    IrsaliyeTarihi = DateTime.Now
                };

                var detaylar = new List<CikisIrsaliyeDetay>();
                
                // Stok kontrolü ve detay oluşturma
                foreach (var item in itemsToAdd)
                {
                    try
                    {
                        if (islenenStokKartiIdler.Contains(item.StokKarti.StokKartiId))
                        {
                            failedItems.Add((item, "Bu ürün zaten işlenmiş."));
                            continue;
                        }

                        // Stok kontrolü
                        var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, item.StokKarti.StokKartiId);
                        var mevcutMiktar = bayiStok?.Miktar ?? 0;
                        
                        if (mevcutMiktar < item.Adet)
                        {
                            failedItems.Add((item, $"Yetersiz stok. Mevcut: {mevcutMiktar}, İstenen: {item.Adet}"));
                            continue;
                        }

                        detaylar.Add(new CikisIrsaliyeDetay
                        {
                            StokKartiId = item.StokKarti.StokKartiId,
                            Miktar = item.Adet
                        });

                        islenenStokKartiIdler.Add(item.StokKarti.StokKartiId);
                        
                        // Başarılı işlemlerin kullanılan barkodlarını işaretle
                        if (item.KullanilanBarkodlar != null && item.KullanilanBarkodlar.Count > 0)
                        {
                            foreach (var barkod in item.KullanilanBarkodlar)
                            {
                                ProcessedBarcodes.Add(barkod);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        failedItems.Add((item, $"Beklenmeyen hata: {ex.Message}"));
                    }
                }

                if (detaylar.Count == 0)
                {
                    MessageBox.Show("Çıkarılabilecek ürün bulunamadı.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    AddButton.IsEnabled = true;
                    return;
                }

                // Çıkış irsaliyesi oluştur
                var (basarili, mesaj, irsaliyeId) = await _cikisIrsaliyeService.CikisIrsaliyesiOlusturAsync(irsaliye, detaylar);
                
                if (!basarili || !irsaliyeId.HasValue)
                {
                    MessageBox.Show($"Çıkış irsaliyesi oluşturulamadı: {mesaj}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    AddButton.IsEnabled = true;
                    return;
                }

                // İrsaliyeyi direkt tamamla (stok azaltma için)
                var (tamamlandi, tamamlandiMesaj) = await _cikisIrsaliyeService.CikisIrsaliyeTamamlaAsync(irsaliyeId.Value, _currentUser);
                
                if (tamamlandi)
                {
                    // Çıkış faturası için ayrı bir tablo yok, çıkış irsaliyesi fatura olarak kullanılıyor
                    successCount = detaylar.Count;
                    string successMessage = $"✓ {successCount} ürün başarıyla stoktan çıkarıldı.\nÇıkış İrsaliye No: {irsaliyeNo}";
                    
                    if (failedItems.Count > 0)
                    {
                        successMessage += $"\n\n✗ {failedItems.Count} ürün çıkarılırken hata oluştu:\n";
                        successMessage += new string('─', 50) + "\n";
                        
                        foreach (var (item, errorMsg) in failedItems)
                        {
                            var barkodlar = item.KullanilanBarkodlar != null && item.KullanilanBarkodlar.Count > 0 
                                ? string.Join(", ", item.KullanilanBarkodlar) 
                                : "Barkod bilgisi yok";
                            successMessage += $"\n• {item.StokKarti.StokAdi}";
                            successMessage += $"\n  Barkod(lar): {barkodlar}";
                            successMessage += $"\n  Adet: {item.Adet}";
                            successMessage += $"\n  Hata: {errorMsg}\n";
                        }
                    }

                    MessageBox.Show(successMessage, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show($"İrsaliye tamamlanamadı: {tamamlandiMesaj}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    AddButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok çıkışı yapılırken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                AddButton.IsEnabled = true;
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

