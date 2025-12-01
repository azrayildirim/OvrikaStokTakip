using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using Microsoft.Web.WebView2.Wpf;

namespace OvrikaStokTakip.Windows
{
    public partial class PdfGorselSecimWindow : Window
    {
        private readonly string _pdfDosyaYolu;
        private List<string> _tumSatirlar = new List<string>();
        private PdfDocument? _pdfDocument;
        private WebView2? _webView;
        public PdfIrsaliyeVerisi? SecilenVeri { get; private set; }

        public PdfGorselSecimWindow(string pdfDosyaYolu)
        {
            InitializeComponent();
            _pdfDosyaYolu = pdfDosyaYolu;
            Loaded += PdfGorselSecimWindow_Loaded;
        }

        private async void PdfGorselSecimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await LoadPdfAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"PDF yükleme hatası: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                this.Close();
            }
        }

        private async System.Threading.Tasks.Task LoadPdfAsync()
        {
            try
            {
                txtDurum.Text = "PDF yükleniyor...";

                // WebView2 oluştur ve PDF'i yükle
                _webView = new WebView2();
                pdfViewerContainer.Children.Add(_webView);
                
                await _webView.EnsureCoreWebView2Async(null);
                
                // PDF dosyasını WebView2'de göster
                _webView.Source = new Uri(_pdfDosyaYolu);
                
                txtYukleniyor.Visibility = Visibility.Collapsed;
                txtDurum.Text = "✓ PDF yüklendi. Soldaki PDF'den tabloyu seçip kopyalayın (Ctrl+C), sağa yapıştırın (Ctrl+V).";

                // Arka planda irsaliye bilgilerini çıkar
                await System.Threading.Tasks.Task.Run(() =>
                {
                    _pdfDocument = PdfDocument.Open(_pdfDosyaYolu);
                    
                    var metinBuilder = new System.Text.StringBuilder();
                    foreach (var page in _pdfDocument.GetPages())
                    {
                        metinBuilder.Append(page.Text);
                    }
                    
                    var tumMetin = metinBuilder.ToString();
                    _tumSatirlar = tumMetin.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList();
                });
            }
            catch (Exception ex)
            {
                txtYukleniyor.Text = $"PDF yükleme hatası: {ex.Message}";
                MessageBox.Show($"PDF görüntüleme hatası: {ex.Message}\n\nWebView2 Runtime gerekebilir.", 
                    "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPdfAc_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // PDF'i harici olarak da aç (isteğe bağlı)
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = _pdfDosyaYolu,
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
                
                txtDurum.Text = "✓ PDF harici pencerede de açıldı.";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"PDF açma hatası: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TxtYapistirmaAlani_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // Ctrl+V yakalandığında tablo olarak yapıştır
            if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                e.Handled = true;
                BtnYapistir_Click(sender, e);
            }
        }

        private void BtnYapistir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (Clipboard.ContainsText())
                {
                    var clipboardText = Clipboard.GetText();
                    txtYapistirmaAlani.Text = clipboardText;
                    
                    // Otomatik olarak tablo görünümüne çevir
                    YapistirVeTabloOlustur();
                }
                else
                {
                    MessageBox.Show("Panoda metin bulunamadı!\n\nÖnce PDF'den tabloyu seçip kopyalayın (Ctrl+C).", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Yapıştırma hatası: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnMetinGorumu_Click(object sender, RoutedEventArgs e)
        {
            // Tablo görünümünden metin görünümüne geç
            dgTablo.Visibility = Visibility.Collapsed;
            txtYapistirmaAlani.Visibility = Visibility.Visible;
            btnMetinGorumu.Visibility = Visibility.Collapsed;
            
            txtDurum.Text = "Metin görünümüne geçildi.";
        }

        private void YapistirVeTabloOlustur()
        {
            try
            {
                var clipboardText = txtYapistirmaAlani.Text;
                
                if (string.IsNullOrWhiteSpace(clipboardText))
                {
                    MessageBox.Show("Yapıştırma alanı boş!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                // Satırlara ayır
                var lines = clipboardText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(l => !string.IsNullOrWhiteSpace(l))
                    .ToList();
                
                if (lines.Count == 0)
                {
                    MessageBox.Show("Yapıştırılan veri boş!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // DataTable oluştur
                var dataTable = new DataTable();
                
                // TAB karakteri varsa tab-separated, yoksa fixed-width olarak parse et
                bool hasTab = lines.Any(l => l.Contains('\t'));
                
                if (hasTab)
                {
                    // Tab-separated parsing
                    int maxColumns = lines.Max(l => l.Split('\t').Length);
                    
                    for (int i = 0; i < maxColumns; i++)
                    {
                        dataTable.Columns.Add($"Sütun{i + 1}", typeof(string));
                    }
                    
                    foreach (var line in lines)
                    {
                        var values = line.Split('\t');
                        var row = dataTable.NewRow();
                        for (int i = 0; i < Math.Min(values.Length, maxColumns); i++)
                        {
                            row[i] = values[i]?.Trim() ?? "";
                        }
                        dataTable.Rows.Add(row);
                    }
                }
                else
                {
                    // Akıllı boşluk-based parsing
                    // 2 veya daha fazla boşluk karakterini sütun ayırıcı olarak kullan
                    var allValues = new List<string[]>();
                    
                    foreach (var line in lines)
                    {
                        // 2+ boşluk veya \t ile ayır
                        var parts = System.Text.RegularExpressions.Regex.Split(line, @"\s{2,}|\t")
                            .Where(p => !string.IsNullOrWhiteSpace(p))
                            .Select(p => p.Trim())
                            .ToArray();
                        
                        if (parts.Length > 0)
                            allValues.Add(parts);
                    }
                    
                    if (allValues.Count == 0)
                    {
                        MessageBox.Show("Tablo verisi ayrıştırılamadı!", "Uyarı", 
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                    
                    int maxColumns = allValues.Max(v => v.Length);
                    
                    // Sütunları oluştur
                    for (int i = 0; i < maxColumns; i++)
                    {
                        dataTable.Columns.Add($"Sütun{i + 1}", typeof(string));
                    }
                    
                    // Satırları ekle
                    foreach (var values in allValues)
                    {
                        var row = dataTable.NewRow();
                        for (int i = 0; i < Math.Min(values.Length, maxColumns); i++)
                        {
                            row[i] = values[i];
                        }
                        dataTable.Rows.Add(row);
                    }
                }

                // DataGrid'e bağla
                dgTablo.ItemsSource = dataTable.DefaultView;
                dgTablo.Visibility = Visibility.Visible;
                txtYapistirmaAlani.Visibility = Visibility.Collapsed;
                btnMetinGorumu.Visibility = Visibility.Visible;
                
                txtYapistirmaBilgi.Text = $"📊 Tablo: {dataTable.Rows.Count} satır, {dataTable.Columns.Count} sütun";
                btnDevamEt.IsEnabled = true;
                
                // Kullanıcıya bilgi ver
                var msg = $"✓ {dataTable.Rows.Count} satır, {dataTable.Columns.Count} sütun yüklendi!\n\n" +
                          $"Tablo Excel gibi düzenlenebilir.\n" +
                          $"Doğru mu kontrol edin, sonra 'Devam Et' butonuna tıklayın.";
                txtDurum.Text = msg.Replace("\n\n", " ").Replace("\n", " ");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Tablo oluşturma hatası: {ex.Message}\n\nMetin görünümünde kalınıyor.", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                    
                // Hata olursa metin görünümünde kal
                dgTablo.Visibility = Visibility.Collapsed;
                txtYapistirmaAlani.Visibility = Visibility.Visible;
                btnDevamEt.IsEnabled = true;
            }
        }

        private void TxtYapistirmaAlani_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            // TextChanged olayını pasif tut, çünkü otomatik tablo dönüşümü yapıyoruz
        }

        private void BtnDevamEt_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                List<string> kulllanilacakSatirlar = new List<string>();

                // DataGrid'den veri al
                if (dgTablo.Visibility == Visibility.Visible && dgTablo.ItemsSource != null)
                {
                    var dataView = dgTablo.ItemsSource as DataView;
                    if (dataView != null && dataView.Table != null)
                    {
                        foreach (DataRowView row in dataView)
                        {
                            var rowValues = new List<string>();
                            foreach (DataColumn col in dataView.Table.Columns)
                            {
                                var value = row[col.ColumnName];
                                rowValues.Add(value?.ToString() ?? "");
                            }
                            kulllanilacakSatirlar.Add(string.Join("\t", rowValues));
                        }
                    }
                }
                // TextBox'tan veri al
                else if (!string.IsNullOrWhiteSpace(txtYapistirmaAlani.Text))
                {
                    kulllanilacakSatirlar = txtYapistirmaAlani.Text
                        .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim())
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .ToList();
                }

                if (kulllanilacakSatirlar.Count == 0)
                {
                    MessageBox.Show("Lütfen PDF'den tabloyu kopyalayıp yapıştırın!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Veriyi oluştur
                SecilenVeri = new PdfIrsaliyeVerisi
                {
                    Detaylar = new List<PdfIrsaliyeDetay>(),
                    HamSatirlar = kulllanilacakSatirlar.Select((s, i) => new PdfHamSatir 
                    { 
                        SatirNo = i + 1, 
                        HamVeri = s 
                    }).ToList()
                };

                // İrsaliye bilgilerini PDF'nin tamamından al
                var tumMetin = string.Join("\n", _tumSatirlar);
                SecilenVeri.IrsaliyeNo = IrsaliyeNoBul(tumMetin);
                SecilenVeri.IrsaliyeTarihi = IrsaliyeTarihiBul(tumMetin);
                SecilenVeri.BayiAdi = BayiAdiBul(tumMetin);

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Basit parse metodları (PdfIrsaliyeService'den kopyalandı)
        private string? IrsaliyeNoBul(string metin)
        {
            var patterns = new[]
            {
                @"İrsaliye\s*[Nn]o[\.:]?\s*:?\s*([A-Z0-9\-]+)",
                @"İrsaliye\s*[Nn]umarası[\.:]?\s*:?\s*([A-Z0-9\-]+)"
            };

            foreach (var pattern in patterns)
            {
                var match = System.Text.RegularExpressions.Regex.Match(metin, pattern);
                if (match.Success && match.Groups.Count > 1)
                    return match.Groups[1].Value.Trim();
            }
            return null;
        }

        private DateTime? IrsaliyeTarihiBul(string metin)
        {
            var pattern = @"(\d{1,2}[\./\-]\d{1,2}[\./\-]\d{2,4})";
            var matches = System.Text.RegularExpressions.Regex.Matches(metin, pattern);
            
            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                if (DateTime.TryParse(match.Value, out DateTime tarih))
                    return tarih;
            }
            return null;
        }

        private string? BayiAdiBul(string metin)
        {
            var patterns = new[] { @"Bayi[\.:]?\s*:?\s*([^\n]+)", @"Firma[\.:]?\s*:?\s*([^\n]+)" };
            
            foreach (var pattern in patterns)
            {
                var match = System.Text.RegularExpressions.Regex.Match(metin, pattern);
                if (match.Success && match.Groups.Count > 1)
                    return match.Groups[1].Value.Trim();
            }
            return null;
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _pdfDocument?.Dispose();
            base.OnClosed(e);
        }
    }
}

