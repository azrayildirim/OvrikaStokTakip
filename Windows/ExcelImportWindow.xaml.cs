using System;
using System.Collections.Generic;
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
    public partial class ExcelImportWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private DataSet? _excelDataSet;
        private DataTable? _excelData;
        private List<string> _excelKolonlar = new List<string>();
        private int? _seciliBayiId = null;

        public ExcelImportWindow()
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            
            // ExcelDataReader için encoding desteği
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            
            LoadBayiListesi();
        }

        private async void LoadBayiListesi()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiListesi = new List<Bayi>();
                
                // Placeholder
                bayiListesi.Add(new Bayi { BayiId = -1, BayiAdi = "-- Bayi Seçiniz --" });
                bayiListesi.Add(new Bayi { BayiId = 0, BayiAdi = "📦 Ana Depo" });
                
                // Sadece aktif bayileri ekle
                foreach (var bayi in bayiler.Where(b => b.Aktif))
                {
                    bayiListesi.Add(new Bayi 
                    { 
                        BayiId = bayi.BayiId, 
                        BayiAdi = $"🏢 {bayi.BayiAdi}" 
                    });
                }
                
                cmbBayiSecim.ItemsSource = bayiListesi;
                cmbBayiSecim.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi listesi yüklenirken hata: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbBayiSecim_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbBayiSecim.SelectedValue is int bayiId && bayiId >= 0)
            {
                _seciliBayiId = bayiId == 0 ? null : bayiId; // 0 = Ana Depo = null
                
                // Kolon eşleştirme panelini aktif et
                panelKolonEslestirme.Opacity = 1;
                panelKolonEslestirme.IsEnabled = true;
                
                GuncelleOnizleme();
            }
            else
            {
                _seciliBayiId = null;
                panelKolonEslestirme.Opacity = 0.5;
                panelKolonEslestirme.IsEnabled = false;
                btnImport.IsEnabled = false;
            }
        }

        private void BtnDosyaSec_Click(object sender, RoutedEventArgs e)
        {
            // Önce bayi seçimi kontrolü
            if (_seciliBayiId == null && !(cmbBayiSecim.SelectedValue is int bayiId && bayiId == 0))
            {
                MessageBox.Show("Lütfen önce bir bayi veya Ana Depo seçin!", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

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

                    // Kolon başlıklarını al
                    _excelKolonlar.Clear();
                    foreach (DataColumn column in _excelData.Columns)
                    {
                        _excelKolonlar.Add(column.ColumnName);
                    }

                    // Combobox'ları doldur
                    DoldurKolonComboboxlari();

                    // Dosya bilgisini güncelle
                    txtDosyaBilgi.Text = $"📄 {Path.GetFileName(openFileDialog.FileName)} ({_excelData.Rows.Count} satır)";
                    
                    // Satır sayısı badge'ini göster
                    badgeSatirSayisi.Visibility = Visibility.Visible;
                    txtSatirSayisi.Text = $"{_excelData.Rows.Count} satır";

                    // Otomatik kolon eşleştirme
                    OtomatikKolonEslestir();
                    
                    // Önizlemeyi güncelle
                    GuncelleOnizleme();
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

            cmbStokKodu.ItemsSource = kolonListesi.ToList();
            cmbStokAdi.ItemsSource = kolonListesi.ToList();
            cmbUrunKodu.ItemsSource = kolonListesi.ToList();
            cmbBarkod.ItemsSource = kolonListesi.ToList();
            cmbUrunAile.ItemsSource = kolonListesi.ToList();
            cmbAciklama.ItemsSource = kolonListesi.ToList();
            cmbUstUrunStokKodu.ItemsSource = kolonListesi.ToList();
            cmbGerekliAdet.ItemsSource = kolonListesi.ToList();

            // Varsayılan olarak ilk elemanı seç
            cmbStokKodu.SelectedIndex = 0;
            cmbStokAdi.SelectedIndex = 0;
            cmbUrunKodu.SelectedIndex = 0;
            cmbBarkod.SelectedIndex = 0;
            cmbUrunAile.SelectedIndex = 0;
            cmbAciklama.SelectedIndex = 0;
            cmbUstUrunStokKodu.SelectedIndex = 0;
            cmbGerekliAdet.SelectedIndex = 0;
        }

        private void OtomatikKolonEslestir()
        {
            TryAutoMatch(cmbStokKodu, new[] { "stok_kodu", "stokkodu", "stok kodu", "kod", "stock code", "ürün kodu", "urun kodu" });
            TryAutoMatch(cmbStokAdi, new[] { "stok_adi", "stokadi", "stok adı", "stok adi", "ürün adı", "urun adi", "ad", "name", "açıklama" });
            TryAutoMatch(cmbUrunKodu, new[] { "urun_kodu", "urunkodu", "ürün kodu", "urun kodu", "product code" });
            TryAutoMatch(cmbBarkod, new[] { "barkod", "barcode", "barkodu" });
            TryAutoMatch(cmbUrunAile, new[] { "urun_aile", "urunailesi", "ürün ailesi", "urun ailesi", "aile", "family", "kategori", "category" });
            TryAutoMatch(cmbAciklama, new[] { "aciklama", "açıklama", "description", "not", "notlar" });
            TryAutoMatch(cmbUstUrunStokKodu, new[] { "ust_urun_stok_kodu", "usturunstokkodu", "üst ürün", "parent", "parent code", "ana ürün" });
            TryAutoMatch(cmbGerekliAdet, new[] { "gerekli_adet", "gerekliadet", "gerekli adet", "adet", "required qty", "miktar" });
        }

        private void TryAutoMatch(ComboBox comboBox, string[] possibleNames)
        {
            foreach (var name in possibleNames)
            {
                var match = _excelKolonlar.FirstOrDefault(k => 
                    k.Trim().ToLowerInvariant() == name.ToLowerInvariant() ||
                    k.Trim().ToLowerInvariant().Contains(name.ToLowerInvariant()));
                
                if (match != null)
                {
                    comboBox.SelectedItem = match;
                    return;
                }
            }
        }

        private void Kolon_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            GuncelleOnizleme();
        }

        private void GuncelleOnizleme()
        {
            if (_excelData == null)
            {
                panelBosOnizleme.Visibility = Visibility.Visible;
                dgOnizleme.Visibility = Visibility.Collapsed;
                btnImport.IsEnabled = false;
                txtEslesmeDurumu.Text = "";
                return;
            }

            // Zorunlu alan kontrolü
            bool stokKoduSecili = cmbStokKodu.SelectedIndex > 0;
            bool stokAdiSecili = cmbStokAdi.SelectedIndex > 0;
            bool bayiSecili = cmbBayiSecim.SelectedValue is int bayiId && bayiId >= 0;

            if (!stokKoduSecili || !stokAdiSecili)
            {
                txtEslesmeDurumu.Text = "⚠️ Zorunlu alanları seçin";
                txtEslesmeDurumu.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800"));
                btnImport.IsEnabled = false;
                
                // Yine de mevcut Excel verilerini göster
                GosterExcelVerileri();
                return;
            }

            if (!bayiSecili)
            {
                txtEslesmeDurumu.Text = "⚠️ Bayi seçin";
                txtEslesmeDurumu.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF9800"));
                btnImport.IsEnabled = false;
                return;
            }

            // Eşleşme durumunu göster
            int eslesmeSayisi = 0;
            if (cmbStokKodu.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbStokAdi.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbUrunKodu.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbBarkod.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbUrunAile.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbAciklama.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbUstUrunStokKodu.SelectedIndex > 0) eslesmeSayisi++;
            if (cmbGerekliAdet.SelectedIndex > 0) eslesmeSayisi++;

            txtEslesmeDurumu.Text = $"✓ {eslesmeSayisi} alan eşleştirildi";
            txtEslesmeDurumu.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
            btnImport.IsEnabled = true;

            // Önizleme DataGrid'ini göster
            GosterOnizlemeVerileri();
        }

        private void GosterExcelVerileri()
        {
            if (_excelData == null) return;

            panelBosOnizleme.Visibility = Visibility.Collapsed;
            dgOnizleme.Visibility = Visibility.Visible;

            // DataGrid kolonlarını temizle ve Excel kolonlarını ekle
            dgOnizleme.Columns.Clear();
            dgOnizleme.AutoGenerateColumns = false;

            foreach (var kolon in _excelKolonlar)
            {
                dgOnizleme.Columns.Add(new DataGridTextColumn
                {
                    Header = kolon,
                    Binding = new System.Windows.Data.Binding($"[{kolon}]"),
                    Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                    MinWidth = 100
                });
            }

            // İlk 100 satırı göster
            var onizlemeData = _excelData.AsEnumerable().Take(100).CopyToDataTable();
            dgOnizleme.ItemsSource = onizlemeData.DefaultView;
        }

        private void GosterOnizlemeVerileri()
        {
            if (_excelData == null) return;

            panelBosOnizleme.Visibility = Visibility.Collapsed;
            dgOnizleme.Visibility = Visibility.Visible;

            // Eşleştirilmiş kolonlarla yeni DataTable oluştur
            var onizlemeTable = new DataTable();
            var eslesmeler = new Dictionary<string, ComboBox>
            {
                { "Stok Kodu", cmbStokKodu },
                { "Stok Adı", cmbStokAdi },
                { "Ürün Kodu", cmbUrunKodu },
                { "Barkod", cmbBarkod },
                { "Ürün Ailesi", cmbUrunAile },
                { "Açıklama", cmbAciklama },
                { "Üst Ürün Kodu", cmbUstUrunStokKodu },
                { "Gerekli Adet", cmbGerekliAdet }
            };

            // DataGrid kolonlarını temizle
            dgOnizleme.Columns.Clear();
            dgOnizleme.AutoGenerateColumns = false;

            // Seçili kolonları ekle
            foreach (var eslesme in eslesmeler)
            {
                if (eslesme.Value.SelectedIndex > 0)
                {
                    onizlemeTable.Columns.Add(eslesme.Key);
                    
                    dgOnizleme.Columns.Add(new DataGridTextColumn
                    {
                        Header = eslesme.Key,
                        Binding = new System.Windows.Data.Binding(eslesme.Key),
                        Width = new DataGridLength(1, DataGridLengthUnitType.Star),
                        MinWidth = 100
                    });
                }
            }

            // Veri satırlarını ekle (ilk 100)
            int satirNo = 0;
            foreach (DataRow row in _excelData.Rows)
            {
                satirNo++;
                if (satirNo > 100) break;

                var dataRow = onizlemeTable.NewRow();
                
                foreach (var eslesme in eslesmeler)
                {
                    if (eslesme.Value.SelectedIndex > 0)
                    {
                        var kolonAdi = eslesme.Value.SelectedItem as string;
                        var deger = row[kolonAdi!]?.ToString() ?? "";
                        dataRow[eslesme.Key] = deger;
                    }
                }
                
                onizlemeTable.Rows.Add(dataRow);
            }

            dgOnizleme.ItemsSource = onizlemeTable.DefaultView;
        }

        private async void BtnImport_Click(object sender, RoutedEventArgs e)
        {
            if (_excelData == null)
            {
                MessageBox.Show("Önce Excel dosyası seçmelisiniz!", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Toplamda {_excelData.Rows.Count} satır import edilecek.\n\nDevam etmek istiyor musunuz?",
                "Import Onayı",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                btnImport.IsEnabled = false;
                txtImportDurum.Text = "Import ediliyor...";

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
                        stokKarti.UrunAile = GetRowValue(row, cmbUrunAile);
                        stokKarti.Aciklama = GetRowValue(row, cmbAciklama);
                        stokKarti.UstUrunStokKodu = GetRowValue(row, cmbUstUrunStokKodu);

                        // Sayısal alanlar
                        var gerekliAdetStr = GetRowValue(row, cmbGerekliAdet);
                        stokKarti.GerekliAdet = int.TryParse(gerekliAdetStr, out var adet) ? adet : 1;

                        // Bayi ID
                        stokKarti.BayiId = _seciliBayiId;
                        stokKarti.OlusturmaTarihi = DateTime.Now;

                        // Veritabanına ekle
                        await _stokKartiRepository.StokKartiEkleAsync(stokKarti);
                        basarili++;

                        // İlerleme güncelle
                        if (satirNo % 10 == 0)
                        {
                            txtImportDurum.Text = $"Import ediliyor... ({satirNo}/{_excelData.Rows.Count})";
                        }
                    }
                    catch (Exception ex)
                    {
                        hatali++;
                        if (hatalar.Count < 20)
                            hatalar.Add($"Satır {satirNo}: {ex.Message}");
                    }
                }

                // Sonuç mesajı
                var mesaj = $"Import tamamlandı!\n\n✅ Başarılı: {basarili}\n❌ Hatalı: {hatali}";
                
                if (hatalar.Count > 0)
                {
                    mesaj += "\n\nİlk hatalar:\n";
                    mesaj += string.Join("\n", hatalar.Take(10));
                    if (hatalar.Count > 10)
                        mesaj += $"\n... ve {hatalar.Count - 10} hata daha";
                }

                MessageBox.Show(mesaj, "Import Sonucu",
                    MessageBoxButton.OK, 
                    hatali > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);

                if (basarili > 0)
                {
                    DialogResult = true;
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Import işlemi sırasında hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnImport.IsEnabled = true;
                txtImportDurum.Text = "";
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

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            _excelDataSet?.Dispose();
            DialogResult = false;
            this.Close();
        }
    }
}

