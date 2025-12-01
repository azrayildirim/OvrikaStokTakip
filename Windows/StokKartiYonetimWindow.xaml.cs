using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using ExcelDataReader;
using Microsoft.Win32;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiYonetimWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private DataSet? _excelDataSet;
        private DataTable? _excelData;
        private List<string> _excelKolonlar = new List<string>();
        private DataTable? _onizlemeData;
        private ObservableCollection<StokKartiTableItem> _tumStokListesi = new ObservableCollection<StokKartiTableItem>();
        private ObservableCollection<StokKartiTableItem> _filtreliListe = new ObservableCollection<StokKartiTableItem>();

        public StokKartiYonetimWindow()
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            
            // ExcelDataReader için encoding desteği
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            
            // Pencere yüklendikten sonra verileri çek
            Loaded += StokKartiYonetimWindow_Loaded;
        }

        private async void StokKartiYonetimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBayiListesi();
            LoadStokKartlari();
        }

        private async Task LoadBayiListesi()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiListesi = new List<Bayi>();
                
                // "Tümü" seçeneği için özel item
                bayiListesi.Add(new Bayi { BayiId = -1, BayiAdi = "Tümü (Ana Depo + Tüm Bayiler)" });
                bayiListesi.Add(new Bayi { BayiId = 0, BayiAdi = "📦 Sadece Ana Depo" });
                
                // Tüm bayileri ekle
                foreach (var bayi in bayiler)
                {
                    bayiListesi.Add(new Bayi 
                    { 
                        BayiId = bayi.BayiId, 
                        BayiAdi = $"🏢 {bayi.BayiAdi}" 
                    });
                }
                
                cmbBayiFiltre.ItemsSource = bayiListesi;
                cmbBayiFiltre.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi listesi yüklenirken hata: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadStokKartlari()
        {
            try
            {
                var tumStoklar = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                var anaUrunler = tumStoklar.Where(s => string.IsNullOrWhiteSpace(s.UstUrunStokKodu)).ToList();
                
                if (txtToplamStok != null)
                    txtToplamStok.Text = $"Toplam: {tumStoklar.Count} stok kartı ({anaUrunler.Count} ana ürün)";

                _tumStokListesi.Clear();

                foreach (var anaUrun in anaUrunler)
                {
                    // Ana ürünü ekle
                    _tumStokListesi.Add(new StokKartiTableItem
                    {
                        StokKartiId = anaUrun.StokKartiId,
                        StokKodu = anaUrun.StokKodu,
                        StokAdi = anaUrun.StokAdi,
                        UrunKodu = anaUrun.UrunKodu ?? "-",
                        Barkod = anaUrun.Barkod ?? "-",
                        Aciklama = anaUrun.Aciklama ?? "",
                        StokMiktari = anaUrun.StokMiktari,
                        UstUrunStokKodu = "-",
                        GerekliAdet = 1,
                        Icon = "📦",
                        IsAnaUrun = true,
                        Level = 0,
                        BayiId = anaUrun.BayiId ?? 0
                    });

                    // Alt ürünleri ekle
                    var altUrunler = tumStoklar.Where(s => s.UstUrunStokKodu == anaUrun.StokKodu).ToList();
                    foreach (var altUrun in altUrunler)
                    {
                        _tumStokListesi.Add(new StokKartiTableItem
                        {
                            StokKartiId = altUrun.StokKartiId,
                            StokKodu = altUrun.StokKodu,
                            StokAdi = altUrun.StokAdi,
                            UrunKodu = altUrun.UrunKodu ?? "-",
                            Barkod = altUrun.Barkod ?? "-",
                            Aciklama = altUrun.Aciklama ?? "",
                            StokMiktari = altUrun.StokMiktari,
                            UstUrunStokKodu = altUrun.UstUrunStokKodu ?? "-",
                            GerekliAdet = altUrun.GerekliAdet,
                            Icon = "└─ 📄",
                            IsAnaUrun = false,
                            Level = 1,
                            BayiId = altUrun.BayiId ?? 0
                        });
                    }
                }

                UygulaFiltreler();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartları yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UygulaFiltreler()
        {
            if (dgStokKartlari == null) return; // Pencere henüz yüklenmemişse çık
            
            var aramaMetni = txtArama?.Text?.ToLower() ?? "";
            var seciliFiltre = cmbFiltre?.SelectedIndex ?? 0;
            var seciliBayiId = (cmbBayiFiltre?.SelectedValue as int?) ?? -1;

            var filtrelenmis = _tumStokListesi.AsEnumerable();

            // Arama filtresi
            if (!string.IsNullOrWhiteSpace(aramaMetni))
            {
                filtrelenmis = filtrelenmis.Where(s =>
                    s.StokKodu.ToLower().Contains(aramaMetni) ||
                    s.StokAdi.ToLower().Contains(aramaMetni) ||
                    s.UrunKodu.ToLower().Contains(aramaMetni) ||
                    s.Barkod.ToLower().Contains(aramaMetni) ||
                    s.Aciklama.ToLower().Contains(aramaMetni)
                );
            }

            // Tip filtresi
            switch (seciliFiltre)
            {
                case 1: // Sadece Ana Ürünler
                    filtrelenmis = filtrelenmis.Where(s => s.IsAnaUrun);
                    break;
                case 2: // Sadece Alt Ürünler
                    filtrelenmis = filtrelenmis.Where(s => !s.IsAnaUrun);
                    break;
                case 3: // Stokta Var
                    filtrelenmis = filtrelenmis.Where(s => s.StokMiktari > 0);
                    break;
                case 4: // Stokta Yok
                    filtrelenmis = filtrelenmis.Where(s => s.StokMiktari == 0);
                    break;
            }

            // Bayi filtresi
            if (seciliBayiId != -1) // -1 = Tümü
            {
                filtrelenmis = filtrelenmis.Where(s => s.BayiId == seciliBayiId);
            }

            _filtreliListe = new ObservableCollection<StokKartiTableItem>(filtrelenmis);
            dgStokKartlari.ItemsSource = _filtreliListe;
        }

        private void CmbBayiFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0)
                UygulaFiltreler();
        }

        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0) // Veri yüklendiyse filtrele
                UygulaFiltreler();
        }

        private void CmbFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0) // Veri yüklendiyse filtrele
                UygulaFiltreler();
        }

        private void BtnTemizle_Click(object sender, RoutedEventArgs e)
        {
            if (txtArama != null && cmbFiltre != null)
            {
                txtArama.Text = "";
                cmbFiltre.SelectedIndex = 0;
            }
        }

        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            LoadStokKartlari();
            MessageBox.Show("Stok kartları başarıyla yenilendi!", "Bilgi",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void BtnDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag == null) return;

            var stokKartiId = Convert.ToInt32(button.Tag);

            try
            {
                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId);
                if (stokKarti == null)
                {
                    MessageBox.Show("Stok kartı bulunamadı!", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var duzenleWindow = new StokKartiDuzenleWindow(stokKarti);
                duzenleWindow.Owner = this;
                
                if (duzenleWindow.ShowDialog() == true)
                {
                    LoadStokKartlari();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı düzenlenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag == null) return;

            var stokKartiId = Convert.ToInt32(button.Tag);

            try
            {
                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId);
                if (stokKarti == null)
                {
                    MessageBox.Show("Stok kartı bulunamadı!", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var result = MessageBox.Show(
                    $"'{stokKarti.StokAdi}' stok kartını silmek istediğinize emin misiniz?\n\nStok Kodu: {stokKarti.StokKodu}",
                    "Silme Onayı",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    var silindi = await _stokKartiRepository.StokKartiSilAsync(stokKartiId);
                    
                    if (silindi)
                    {
                        MessageBox.Show("Stok kartı başarıyla silindi!", "Başarılı",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadStokKartlari();
                    }
                    else
                    {
                        MessageBox.Show("Stok kartı silinemedi!", "Hata",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı silinirken hata oluştu: {ex.Message}\n\nBu ürün başka kayıtlarda kullanılıyor olabilir.", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnManuelGiris_Click(object sender, RoutedEventArgs e)
        {
            var stokKartiWindow = new StokKartiWindow();
            stokKartiWindow.Owner = this;
            stokKartiWindow.ShowDialog();
            
            // Pencere kapandıktan sonra listeyi yenile
            LoadStokKartlari();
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
                    using (var stream = File.Open(openFileDialog.FileName, FileMode.Open, FileAccess.Read))
                    {
                        IExcelDataReader reader;
                        
                        // Dosya uzantısına göre okuyucu seç
                        var extension = Path.GetExtension(openFileDialog.FileName).ToLower();
                        if (extension == ".xls")
                        {
                            reader = ExcelReaderFactory.CreateBinaryReader(stream);
                        }
                        else if (extension == ".xlsx")
                        {
                            reader = ExcelReaderFactory.CreateOpenXmlReader(stream);
                        }
                        else
                        {
                            throw new Exception("Desteklenmeyen dosya formatı!");
                        }

                        var config = new ExcelDataSetConfiguration
                        {
                            ConfigureDataTable = _ => new ExcelDataTableConfiguration
                            {
                                UseHeaderRow = true
                            }
                        };

                        _excelDataSet = reader.AsDataSet(config);
                        _excelData = _excelDataSet.Tables[0];
                    }

                    // İlk satırı kolon başlıkları olarak al
                    _excelKolonlar.Clear();
                    foreach (DataColumn column in _excelData.Columns)
                    {
                        _excelKolonlar.Add(column.ColumnName);
                    }

                    // Combobox'ları doldur
                    DoldurKolonComboboxlari();

                    // Dosya bilgilerini göster
                    txtDosyaAdi.Text = $"Dosya Adı: {Path.GetFileName(openFileDialog.FileName)}";
                    txtSatirSayisi.Text = $"Toplam Satır: {_excelData.Rows.Count}";

                    // Excel import panelini göster, listeyi gizle
                    panelStokListesi.Visibility = Visibility.Collapsed;
                    panelExcelImport.Visibility = Visibility.Visible;

                    MessageBox.Show("Excel dosyası başarıyla yüklendi!\n\nLütfen kolonları eşleştirin ve önizleyin.",
                        "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Excel dosyası yüklenirken hata oluştu: {ex.Message}", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void DoldurKolonComboboxlari()
        {
            var kolonListesi = new List<string> { "-- Seçilmedi --" };
            kolonListesi.AddRange(_excelKolonlar);

            // Tüm combobox'ları doldur
            cmbStokKodu.ItemsSource = kolonListesi.ToList();
            cmbStokAdi.ItemsSource = kolonListesi.ToList();
            cmbUrunKodu.ItemsSource = kolonListesi.ToList();
            cmbBarkod.ItemsSource = kolonListesi.ToList();
            cmbAciklama.ItemsSource = kolonListesi.ToList();
            cmbStokMiktari.ItemsSource = kolonListesi.ToList();
            cmbUstUrunStokKodu.ItemsSource = kolonListesi.ToList();
            cmbGerekliAdet.ItemsSource = kolonListesi.ToList();
            cmbBayiId.ItemsSource = kolonListesi.ToList();

            // Varsayılan olarak ilk elemanı seç
            cmbStokKodu.SelectedIndex = 0;
            cmbStokAdi.SelectedIndex = 0;
            cmbUrunKodu.SelectedIndex = 0;
            cmbBarkod.SelectedIndex = 0;
            cmbAciklama.SelectedIndex = 0;
            cmbStokMiktari.SelectedIndex = 0;
            cmbUstUrunStokKodu.SelectedIndex = 0;
            cmbGerekliAdet.SelectedIndex = 0;
            cmbBayiId.SelectedIndex = 0;

            // Otomatik eşleştirme dene (kolon adlarına göre)
            OtomatikKolonEslestir();
        }

        private void OtomatikKolonEslestir()
        {
            // Stok Kodu için otomatik eşleştirme
            TryAutoMatch(cmbStokKodu, new[] { "stok_kodu", "stokkodu", "stok kodu", "kod", "stock code" });
            TryAutoMatch(cmbStokAdi, new[] { "stok_adi", "stokadi", "stok adı", "stok adi", "ürün adı", "urun adi", "ad", "name" });
            TryAutoMatch(cmbUrunKodu, new[] { "urun_kodu", "urunkodu", "ürün kodu", "urun kodu", "product code" });
            TryAutoMatch(cmbBarkod, new[] { "barkod", "barcode" });
            TryAutoMatch(cmbAciklama, new[] { "aciklama", "açıklama", "açıklama", "description" });
            TryAutoMatch(cmbStokMiktari, new[] { "stok_miktari", "stokmiktari", "stok miktarı", "miktar", "quantity" });
            TryAutoMatch(cmbUstUrunStokKodu, new[] { "ust_urun_stok_kodu", "usturunstokkodu", "üst ürün", "parent", "parent code" });
            TryAutoMatch(cmbGerekliAdet, new[] { "gerekli_adet", "gerekliadet", "gerekli adet", "adet", "required qty" });
            TryAutoMatch(cmbBayiId, new[] { "bayi_id", "bayiid", "bayi id", "dealer id" });
        }

        private void TryAutoMatch(ComboBox comboBox, string[] possibleNames)
        {
            foreach (var name in possibleNames)
            {
                var match = _excelKolonlar.FirstOrDefault(k => 
                    k.Trim().ToLowerInvariant() == name.ToLowerInvariant());
                
                if (match != null)
                {
                    comboBox.SelectedItem = match;
                    return;
                }
            }
        }

        private void BtnOnizle_Click(object sender, RoutedEventArgs e)
        {
            if (_excelData == null)
            {
                MessageBox.Show("Excel dosyası yüklü değil!", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Zorunlu alanları kontrol et
            if (cmbStokKodu.SelectedIndex == 0 || cmbStokAdi.SelectedIndex == 0)
            {
                MessageBox.Show("Stok Kodu ve Stok Adı alanları zorunludur!", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                _onizlemeData = new DataTable();
                
                // Eşleştirilmiş kolonları DataTable'a ekle
                var eslesmeler = new Dictionary<string, ComboBox>
                {
                    { "StokKodu", cmbStokKodu },
                    { "StokAdi", cmbStokAdi },
                    { "UrunKodu", cmbUrunKodu },
                    { "Barkod", cmbBarkod },
                    { "Aciklama", cmbAciklama },
                    { "StokMiktari", cmbStokMiktari },
                    { "UstUrunStokKodu", cmbUstUrunStokKodu },
                    { "GerekliAdet", cmbGerekliAdet },
                    { "BayiId", cmbBayiId }
                };

                // DataTable kolonlarını oluştur
                foreach (var eslesme in eslesmeler)
                {
                    if (eslesme.Value.SelectedIndex > 0)
                    {
                        _onizlemeData.Columns.Add(eslesme.Key);
                    }
                }

                // Excel verilerini oku
                int satirNo = 0;
                int toplamSatir = _excelData.Rows.Count;
                
                foreach (DataRow row in _excelData.Rows)
                {
                    satirNo++;
                    var dataRow = _onizlemeData.NewRow();
                    
                    foreach (var eslesme in eslesmeler)
                    {
                        if (eslesme.Value.SelectedIndex > 0)
                        {
                            var kolonAdi = eslesme.Value.SelectedItem as string;
                            var deger = row[kolonAdi!]?.ToString() ?? "";
                            dataRow[eslesme.Key] = deger;
                        }
                    }
                    
                    _onizlemeData.Rows.Add(dataRow);
                    
                    // İlk 100 satırla sınırla (önizleme için)
                    if (satirNo >= 100)
                        break;
                }

                dgOnizleme.ItemsSource = _onizlemeData.DefaultView;
                btnImport.IsEnabled = true;
                
                var onizlemeSatir = Math.Min(satirNo, 100);
                
                txtImportDurum.Text = onizlemeSatir < toplamSatir 
                    ? $"Önizleme: {onizlemeSatir} / {toplamSatir} satır" 
                    : $"Toplam: {toplamSatir} satır";

                MessageBox.Show($"Önizleme hazır!\n\n{onizlemeSatir} satır görüntüleniyor.\n\nİmport etmek için 'Import Et' butonuna tıklayın.",
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Önizleme oluşturulurken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (_excelData == null || _onizlemeData == null)
            {
                MessageBox.Show("Önce önizleme yapmalısınız!", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Toplamda {_excelData.Rows.Count} satır import edilecek.\n\nDevam etmek istiyor musunuz?",
                "Onay",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                btnImport.IsEnabled = false;
                btnImport.Content = "Import ediliyor...";

                int basarili = 0;
                int hatali = 0;
                var hatalar = new List<string>();

                int satirNo = 0;
                
                foreach (DataRow row in _excelData.Rows)
                {
                    satirNo++;
                    try
                    {
                        var stokKarti = new StokKarti();

                        // Zorunlu alanlar
                        stokKarti.StokKodu = GetRowValue(row, cmbStokKodu)?.Trim() ?? "";
                        stokKarti.StokAdi = GetRowValue(row, cmbStokAdi)?.Trim() ?? "";

                        if (string.IsNullOrWhiteSpace(stokKarti.StokKodu) || string.IsNullOrWhiteSpace(stokKarti.StokAdi))
                        {
                            hatali++;
                            hatalar.Add($"Satır {satirNo}: Stok kodu veya stok adı boş");
                            continue;
                        }

                        // Opsiyonel alanlar
                        stokKarti.UrunKodu = GetRowValue(row, cmbUrunKodu);
                        stokKarti.Barkod = GetRowValue(row, cmbBarkod);
                        stokKarti.Aciklama = GetRowValue(row, cmbAciklama);
                        stokKarti.UstUrunStokKodu = GetRowValue(row, cmbUstUrunStokKodu);

                        // Sayısal alanlar
                        var stokMiktariStr = GetRowValue(row, cmbStokMiktari);
                        stokKarti.StokMiktari = int.TryParse(stokMiktariStr, out var miktar) ? miktar : 0;

                        var gerekliAdetStr = GetRowValue(row, cmbGerekliAdet);
                        stokKarti.GerekliAdet = int.TryParse(gerekliAdetStr, out var adet) ? adet : 1;

                        var bayiIdStr = GetRowValue(row, cmbBayiId);
                        stokKarti.BayiId = int.TryParse(bayiIdStr, out var bayiId) ? bayiId : null;

                        stokKarti.OlusturmaTarihi = DateTime.Now;

                        // Veritabanına ekle
                        await _stokKartiRepository.StokKartiEkleAsync(stokKarti);
                        basarili++;
                    }
                    catch (Exception ex)
                    {
                        hatali++;
                        hatalar.Add($"Satır {satirNo}: {ex.Message}");
                    }
                }

                // Sonuç mesajı
                var mesaj = $"Import tamamlandı!\n\n✅ Başarılı: {basarili}\n❌ Hatalı: {hatali}";
                
                if (hatalar.Count > 0)
                {
                    mesaj += "\n\nİlk 10 hata:\n";
                    mesaj += string.Join("\n", hatalar.Take(10));
                }

                MessageBox.Show(mesaj, "Import Sonucu",
                    MessageBoxButton.OK, 
                    hatali > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);

                // Temizle ve listeyi yenile
                BtnIptalExcel_Click(sender, e);
                LoadStokKartlari();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import işlemi sırasında hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnImport.IsEnabled = true;
                btnImport.Content = "Import Et";
            }
        }

        private string? GetRowValue(DataRow row, ComboBox comboBox)
        {
            if (comboBox.SelectedIndex <= 0)
                return null;

            var kolonAdi = comboBox.SelectedItem as string;
            var value = row[kolonAdi!]?.ToString()?.Trim();
            
            return string.IsNullOrEmpty(value) ? null : value;
        }

        private void BtnIptalExcel_Click(object sender, RoutedEventArgs e)
        {
            _excelDataSet?.Dispose();
            _excelDataSet = null;
            _excelData = null;
            _excelKolonlar.Clear();
            _onizlemeData = null;

            dgOnizleme.ItemsSource = null;
            btnImport.IsEnabled = false;

            panelExcelImport.Visibility = Visibility.Collapsed;
            panelStokListesi.Visibility = Visibility.Visible;
        }
    }

    // DataGrid için düz liste elemanı
    public class StokKartiTableItem
    {
        public int StokKartiId { get; set; }
        public string StokKodu { get; set; } = "";
        public string StokAdi { get; set; } = "";
        public string UrunKodu { get; set; } = "";
        public string Barkod { get; set; } = "";
        public string Aciklama { get; set; } = "";
        public int StokMiktari { get; set; }
        public string UstUrunStokKodu { get; set; } = "";
        public int GerekliAdet { get; set; } = 1;
        public string Icon { get; set; } = "📦";
        public bool IsAnaUrun { get; set; } = true;
        public int Level { get; set; } = 0;
        public int BayiId { get; set; } = 0; // 0 = Ana Depo

        public string GerekliAdetText => GerekliAdet > 1 ? $"x{GerekliAdet}" : "-";
        
        // Girintili görünüm için margin
        public Thickness StokKoduMargin => new Thickness(Level * 20, 0, 0, 0);
        public Thickness StokAdiMargin => new Thickness(Level * 20, 0, 0, 0);
        
        // Renk ayarları
        public string StokKoduColor => IsAnaUrun ? "#673AB7" : "#9C27B0";
        public string StokAdiColor => IsAnaUrun ? "#424242" : "#757575";
        public FontWeight StokAdiFontWeight => IsAnaUrun ? FontWeights.Bold : FontWeights.Normal;
        
        // Satır arka plan rengi
        public Brush RowBackground => IsAnaUrun 
            ? new SolidColorBrush(Color.FromRgb(255, 255, 255)) 
            : new SolidColorBrush(Color.FromRgb(250, 250, 250));
    }
}

