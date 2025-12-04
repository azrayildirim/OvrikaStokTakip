using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using ExcelDataReader;

namespace OvrikaStokTakip.Windows
{
    public partial class ManuelStokGirisWindow : Window
    {
        private readonly Kullanici _currentUser;
        private readonly int? _bayiId;
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IStokGirisService _stokGirisService;
        private readonly IGirisFaturaRepository _girisFaturaRepository;
        private readonly IBayiRepository _bayiRepository;

        private ObservableCollection<StokKarti> _tumUrunler;
        private ObservableCollection<ManuelStokGirisItem> _secilenUrunler;

        public class ManuelStokGirisItem
        {
            public int StokKartiId { get; set; }
            public string StokKodu { get; set; } = string.Empty;
            public string StokAdi { get; set; } = string.Empty;
            public int Miktar { get; set; }
            public bool AnaUrunMu { get; set; }
            public string? UstUrunStokKodu { get; set; }
            public string Tip => AnaUrunMu ? "Ana Ürün" : "Alt Ürün";
        }

        public ManuelStokGirisWindow(Kullanici currentUser, int? bayiId = null)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _bayiId = bayiId;

            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            _girisFaturaRepository = new GirisFaturaRepository();

            var stokHareketRepository = new StokHareketRepository();
            var bayiStokRepository = new BayiStokRepository();
            var loggerService = new OvrikaStokTakip.Services.LoggerService();
            _stokGirisService = new StokGirisService(_stokKartiRepository, stokHareketRepository, bayiStokRepository, _girisFaturaRepository, loggerService);

            _tumUrunler = new ObservableCollection<StokKarti>();
            _secilenUrunler = new ObservableCollection<ManuelStokGirisItem>();

            cmbUrun.ItemsSource = _tumUrunler;
            dgUrunler.ItemsSource = _secilenUrunler;

            Loaded += ManuelStokGirisWindow_Loaded;
        }

        private async void ManuelStokGirisWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUrunler();
            await LoadBayiBilgisi();
        }

        private async System.Threading.Tasks.Task LoadUrunler()
        {
            try
            {
                var tumUrunler = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                _tumUrunler.Clear();
                
                // Sadece seçili depoya ait ürünleri göster
                int hedefBayiId = _bayiId ?? 0;
                var filtrelenmisUrunler = tumUrunler.Where(u => 
                    u.BayiId == null || u.BayiId == 0 || u.BayiId == hedefBayiId
                ).ToList();
                
                foreach (var urun in filtrelenmisUrunler)
                {
                    _tumUrunler.Add(urun);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ürünler yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadBayiBilgisi()
        {
            try
            {
                if (_bayiId.HasValue && _bayiId.Value > 0)
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(_bayiId.Value);
                    txtBayiBilgisi.Text = bayi?.BayiAdi ?? "Bilinmeyen Bayi";
                }
                else
                {
                    txtBayiBilgisi.Text = "Ana Depo";
                }
            }
            catch (Exception ex)
            {
                txtBayiBilgisi.Text = "Ana Depo";
            }
        }

        private void CmbUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbUrun.SelectedItem is StokKarti secilenUrun)
            {
                // Ürün seçildiğinde otomatik olarak eklenmesini istemiyoruz
            }
        }

        private void CmbUrun_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && cmbUrun.SelectedItem != null)
            {
                BtnEkle_Click(sender, e);
            }
        }

        private void TxtMiktar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !IsNumeric(e.Text);
        }

        private bool IsNumeric(string text)
        {
            return int.TryParse(text, out _);
        }

        private async void BtnEkle_Click(object sender, RoutedEventArgs e)
        {
            if (cmbUrun.SelectedItem is not StokKarti secilenUrun)
            {
                MessageBox.Show("Lütfen bir ürün seçiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtMiktar.Text, out int miktar) || miktar <= 0)
            {
                MessageBox.Show("Lütfen geçerli bir miktar giriniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Ana ürün ise alt ürünlerini de ekle
            if (secilenUrun.AnaUrunMu)
            {
                try
                {
                    var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(secilenUrun.StokKodu);
                    
                    // Ana ürünü ekle
                    UrunEkleVeyaGuncelle(secilenUrun, miktar);
                    
                    // Alt ürünleri ekle (her alt ürün için gerekli_adet * ana_urun_miktar kadar)
                    foreach (var altUrun in altUrunler)
                    {
                        var altUrunMiktar = altUrun.GerekliAdet * miktar;
                        UrunEkleVeyaGuncelle(altUrun, altUrunMiktar);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Alt ürünler yüklenirken hata oluştu: {ex.Message}", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            else
            {
                // Alt ürün ise sadece kendisini ekle
                UrunEkleVeyaGuncelle(secilenUrun, miktar);
            }

            // Formu temizle
            cmbUrun.SelectedItem = null;
            cmbUrun.Text = "";
            txtMiktar.Text = "1";
        }

        private void UrunEkleVeyaGuncelle(StokKarti urun, int miktar)
        {
            // Aynı ürün zaten eklenmişse miktarı artır
            var mevcutItem = _secilenUrunler.FirstOrDefault(x => x.StokKartiId == urun.StokKartiId);
            if (mevcutItem != null)
            {
                mevcutItem.Miktar += miktar;
                dgUrunler.Items.Refresh();
            }
            else
            {
                _secilenUrunler.Add(new ManuelStokGirisItem
                {
                    StokKartiId = urun.StokKartiId,
                    StokKodu = urun.StokKodu,
                    StokAdi = urun.StokAdi,
                    Miktar = miktar,
                    AnaUrunMu = urun.AnaUrunMu,
                    UstUrunStokKodu = urun.UstUrunStokKodu
                });
            }
        }

        private void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is ManuelStokGirisItem item)
            {
                _secilenUrunler.Remove(item);
            }
        }

        private void BtnExcelYukle_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Excel Dosyaları (*.xlsx;*.xls)|*.xlsx;*.xls|Tüm Dosyalar (*.*)|*.*",
                Title = "Excel Dosyası Seçin"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    LoadFromExcel(openFileDialog.FileName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Excel dosyası yüklenirken hata oluştu: {ex.Message}", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void LoadFromExcel(string filePath)
        {
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            using (var stream = File.Open(filePath, FileMode.Open, FileAccess.Read))
            using (var reader = ExcelReaderFactory.CreateReader(stream))
            {
                var dataSet = reader.AsDataSet();
                var dataTable = dataSet.Tables[0];

                if (dataTable.Rows.Count < 2)
                {
                    MessageBox.Show("Excel dosyasında veri bulunamadı.", "Uyarı",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // İlk satır başlık, ikinci satırdan başla
                for (int i = 1; i < dataTable.Rows.Count; i++)
                {
                    var row = dataTable.Rows[i];
                    if (row.ItemArray.Length < 2) continue;

                    // Stok Kodu veya Stok Adı ile ürün bul
                    string stokKodu = row.ItemArray[0]?.ToString() ?? "";
                    string stokAdi = row.ItemArray.Length > 1 ? row.ItemArray[1]?.ToString() ?? "" : "";
                    string miktarStr = row.ItemArray.Length > 2 ? row.ItemArray[2]?.ToString() ?? "1" : "1";

                    var urun = _tumUrunler.FirstOrDefault(u =>
                        u.StokKodu.Equals(stokKodu, StringComparison.OrdinalIgnoreCase) ||
                        u.StokAdi.Equals(stokAdi, StringComparison.OrdinalIgnoreCase));

                    if (urun != null)
                    {
                        if (!int.TryParse(miktarStr, out int miktar)) miktar = 1;

                        // Ana ürün ise alt ürünlerini de ekle
                        if (urun.AnaUrunMu)
                        {
                            try
                            {
                                var altUrunler = _stokKartiRepository.AltUrunleriGetirAsync(urun.StokKodu).Result;
                                
                                // Ana ürünü ekle
                                UrunEkleVeyaGuncelle(urun, miktar);
                                
                                // Alt ürünleri ekle
                                foreach (var altUrun in altUrunler)
                                {
                                    var altUrunMiktar = altUrun.GerekliAdet * miktar;
                                    UrunEkleVeyaGuncelle(altUrun, altUrunMiktar);
                                }
                            }
                            catch
                            {
                                // Hata durumunda sadece ana ürünü ekle
                                UrunEkleVeyaGuncelle(urun, miktar);
                            }
                        }
                        else
                        {
                            // Alt ürün ise sadece kendisini ekle
                            UrunEkleVeyaGuncelle(urun, miktar);
                        }
                    }
                }

                dgUrunler.Items.Refresh();
                MessageBox.Show("Excel dosyası başarıyla yüklendi.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (_secilenUrunler.Count == 0)
            {
                MessageBox.Show("Lütfen en az bir ürün ekleyiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                btnKaydet.IsEnabled = false;

                // Tek bir fatura oluştur
                int hedefBayiId = _bayiId ?? 0;
                var faturaNo = await _girisFaturaRepository.YeniFaturaNoOlusturAsync(hedefBayiId);
                var fatura = new GirisFatura
                {
                    BayiId = hedefBayiId,
                    FaturaNo = faturaNo,
                    FaturaTarihi = DateTime.Now
                };

                var faturaId = await _girisFaturaRepository.FaturaEkleAsync(fatura);

                int successCount = 0;
                var failedItems = new List<string>();

                // Her ürün için stok girişi yap ve fatura detayı ekle
                foreach (var item in _secilenUrunler)
                {
                    try
                    {
                        // Stok girişi yap (aynı fatura ID'si ile)
                        var result = await _stokGirisService.StokGirisiYapAsync(
                            item.StokKartiId,
                            item.Miktar,
                            _currentUser,
                            _bayiId,
                            false, // Alt ürünleri düşme
                            faturaId);

                        if (result.Basarili)
                        {
                            // StokGirisiYapAsync zaten FaturaDetayEkleAsync çağırıyor, tekrar eklemeye gerek yok
                            successCount++;
                        }
                        else
                        {
                            failedItems.Add($"{item.StokAdi}: {result.Mesaj}");
                        }
                    }
                    catch (Exception ex)
                    {
                        failedItems.Add($"{item.StokAdi}: {ex.Message}");
                    }
                }

                string message = $"✓ {successCount} ürün başarıyla stoğa eklendi.\nFatura No: {faturaNo}";
                if (failedItems.Count > 0)
                {
                    message += $"\n\n✗ {failedItems.Count} ürün eklenirken hata oluştu:\n{string.Join("\n", failedItems)}";
                }

                MessageBox.Show(message, successCount == _secilenUrunler.Count ? "Başarılı" : "Kısmen Başarılı",
                    MessageBoxButton.OK, successCount == _secilenUrunler.Count ? MessageBoxImage.Information : MessageBoxImage.Warning);

                if (successCount == _secilenUrunler.Count)
                {
                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok girişi yapılırken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}

