using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StogaEkleWindow : Window
    {
        private readonly List<BarcodeData> _barcodeList;
        private readonly StokAlimService _stokAlimService;
        private readonly IStokGirisService _stokGirisService;
        private readonly Kullanici _currentUser;
        private readonly int? _bayiId;
        private StokAlimAnalizSonucu _analizSonucu;
        
        // İşlenen barkodları dışarıdan erişilebilir yap
        public HashSet<string> ProcessedBarcodes { get; private set; } = new();

        public StogaEkleWindow(List<BarcodeData> barcodeList, Kullanici currentUser, int? bayiId = null)
        {
            InitializeComponent();
            _barcodeList = barcodeList;
            _currentUser = currentUser;
            _bayiId = bayiId;

            // Manual Dependency Injection
            var stokKartiRepository = new StokKartiRepository();
            var stokHareketRepository = new StokHareketRepository();
            var bayiStokRepository = new BayiStokRepository();
            var girisFaturaRepository = new GirisFaturaRepository();
            var loggerService = new OvrikaStokTakip.Services.LoggerService();
            
            _stokAlimService = new StokAlimService(stokKartiRepository);
            _stokGirisService = new StokGirisService(stokKartiRepository, stokHareketRepository, bayiStokRepository, girisFaturaRepository, loggerService);

            Loaded += StogaEkleWindow_Loaded;
        }

        private async void StogaEkleWindow_Loaded(object sender, RoutedEventArgs e)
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
                // Analiz sonucunda dönen tüm ürünlerin (tamamlanan, basit, eksik parça) barkodlarını topla
                var knownBarcodes = new HashSet<string>();
                
                foreach (var item in _analizSonucu.TamamlananUrunler)
                    if (item.KullanilanBarkodlar != null)
                        foreach (var b in item.KullanilanBarkodlar) knownBarcodes.Add(b);
                    
                foreach (var item in _analizSonucu.BasitUrunler)
                    if (item.KullanilanBarkodlar != null)
                        foreach (var b in item.KullanilanBarkodlar) knownBarcodes.Add(b);

                // Eksik parçalar için kullanılan barkodları bulmak biraz daha zor çünkü servis direkt barkod listesi dönmüyor
                // Ancak parça stok kartının barkodu bellidir.
                foreach (var item in _analizSonucu.EksikParcalar)
                {
                    if (!string.IsNullOrEmpty(item.Parca.Barkod))
                        knownBarcodes.Add(item.Parca.Barkod);
                }

                // Listede olup knownBarcodes içinde olmayanlar bilinmeyendir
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
                        
                        // Kartlar oluşturulduktan sonra tekrar analiz et
                        await AnalyzeAndRefreshAsync();
                        return;
                    }
                }

                // Combine Complete and Simple products for the top grid
                var readyProducts = new List<AnalizUrunItem>();
                readyProducts.AddRange(_analizSonucu.TamamlananUrunler);
                readyProducts.AddRange(_analizSonucu.BasitUrunler);

                ReadyProductsGrid.ItemsSource = readyProducts;
                IncompletePartsGrid.ItemsSource = _analizSonucu.EksikParcalar;

                if (readyProducts.Count == 0 && _analizSonucu.EksikParcalar.Count == 0)
                {
                    AddButton.IsEnabled = false;
                    MessageBox.Show("Eklenebilecek tam bir ürün veya basit ürün bulunamadı.", "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    AddButton.IsEnabled = readyProducts.Count > 0;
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

            // Butonu devre dışı bırak - çift tıklamayı önle
            AddButton.IsEnabled = false;

            // Kullanıcı bilgisi constructor'dan geliyor
            var currentUser = _currentUser;

            int successCount = 0;
            var failedItems = new List<(AnalizUrunItem Item, string ErrorMessage)>();
            ProcessedBarcodes.Clear(); // İşlenen barkodları temizle
            
            // Aynı ürünün iki kez işlenmesini önlemek için kontrol
            var islenenStokKartiIdler = new HashSet<int>();

            // Tüm ürünler için tek bir fatura oluştur
            int? faturaId = null;
            string faturaNo = "";
            int hedefBayiId = _bayiId ?? 0;
            
            try
            {
                var girisFaturaRepository = new GirisFaturaRepository();
                faturaNo = await girisFaturaRepository.YeniFaturaNoOlusturAsync(hedefBayiId);
                var fatura = new GirisFatura
                {
                    BayiId = hedefBayiId,
                    FaturaNo = faturaNo,
                    FaturaTarihi = DateTime.Now
                };
                
                faturaId = await girisFaturaRepository.FaturaEkleAsync(fatura);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fatura oluşturulurken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            foreach (var item in itemsToAdd)
            {
                try
                {
                    // Aynı ürünün iki kez işlenmesini önle
                    if (islenenStokKartiIdler.Contains(item.StokKarti.StokKartiId))
                    {
                        failedItems.Add((item, "Bu ürün zaten işlenmiş."));
                        continue;
                    }
                    
                    // If it's a "Tamamlandı" product (Main Product from parts), we do NOT deduct parts (altUrunleriDus = false)
                    // If it's a "Hazır" product (Simple Product), we use default behavior (altUrunleriDus = true), 
                    // though simple products don't have sub-products so it doesn't matter much.
                    
                    bool altUrunleriDus = item.Durum != "Tamamlandı"; 
                    
                    // Bayiye ekleme yapılıyorsa alt ürünleri düşme işlemini devre dışı bırakabiliriz veya kullanıcıya sorabiliriz.
                    // Şimdilik varsayılan olarak: Bayiye eklerken alt ürün düşülmez (çünkü üretim ana depoda olur varsayımı).
                    if (_bayiId.HasValue)
                    {
                        altUrunleriDus = false; 
                    }

                    // Aynı fatura ID'sini kullanarak stok girişi yap
                    var result = await _stokGirisService.StokGirisiYapAsync(
                        item.StokKarti.StokKartiId, 
                        item.Adet, 
                        currentUser, 
                        _bayiId, 
                        altUrunleriDus, 
                        faturaId);
                    
                    // İşlenen ürünü işaretle
                    islenenStokKartiIdler.Add(item.StokKarti.StokKartiId);
                    
                    if (result.Basarili)
                    {
                        successCount++;
                        // Başarılı işlemlerin kullanılan barkodlarını işaretle
                        if (item.KullanilanBarkodlar != null && item.KullanilanBarkodlar.Count > 0)
                        {
                            foreach (var barkod in item.KullanilanBarkodlar)
                            {
                                ProcessedBarcodes.Add(barkod);
                            }
                        }
                    }
                    else
                    {
                        failedItems.Add((item, result.Mesaj));
                    }
                }
                catch (Exception ex)
                {
                    // Bir ürün eklenirken hata olsa bile diğerlerine devam et
                    failedItems.Add((item, $"Beklenmeyen hata: {ex.Message}"));
                }
            }

            // Sonuç mesajını hazırla
            string message = $"✓ {successCount} ürün başarıyla stoğa eklendi.\nFatura No: {faturaNo}";
            
            if (failedItems.Count > 0)
            {
                message += $"\n\n✗ {failedItems.Count} ürün eklenirken hata oluştu:\n";
                message += new string('─', 50) + "\n";
                
                foreach (var (item, errorMsg) in failedItems)
                {
                    var barkodlar = item.KullanilanBarkodlar != null && item.KullanilanBarkodlar.Count > 0 
                        ? string.Join(", ", item.KullanilanBarkodlar) 
                        : "Barkod bilgisi yok";
                    message += $"\n• {item.StokKarti.StokAdi}";
                    message += $"\n  Barkod(lar): {barkodlar}";
                    message += $"\n  Adet: {item.Adet}";
                    message += $"\n  Hata: {errorMsg}\n";
                }

                // Yeniden deneme seçeneği sun
                var result = MessageBox.Show(
                    message + "\n" + new string('─', 50) + "\n\nHatalı ürünleri yeniden denemek ister misiniz?",
                    "İşlem Sonucu",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    // Başarılı olanları listeden çıkar, sadece hatalı olanları bırak
                    var retryItems = failedItems.Select(f => f.Item).ToList();
                    ReadyProductsGrid.ItemsSource = retryItems;
                    // Tekrar analiz et
                    await AnalyzeAndRefreshAsync();
                    // Butonu tekrar etkinleştir
                    AddButton.IsEnabled = true;
                    return; // Pencereyi kapatma, kullanıcı tekrar deneyebilsin
                }
            }
            else
            {
                MessageBox.Show(message, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            // Butonu tekrar etkinleştir (eğer pencere kapanmıyorsa)
            AddButton.IsEnabled = true;

            // Başarılı işlem sonrası ana pencereye geri dön
            this.DialogResult = true;
            this.Close();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
