using System.Windows;
using System.Diagnostics;
using OvrikaStokTakip.Models;
using OvrikaStokTakip.BLL;

namespace OvrikaStokTakip.Windows
{
    public partial class IrsaliyeDetayWindow : Window
    {
        private readonly Irsaliye _irsaliye;
        private readonly IPdfIrsaliyeService _pdfService;

        public IrsaliyeDetayWindow(Irsaliye irsaliye)
        {
            InitializeComponent();
            _irsaliye = irsaliye;
            _pdfService = new PdfIrsaliyeService();
            
            LoadData();
        }

        private void LoadData()
        {
            var tip = _irsaliye.IrsaliyeTipi == "GELEN" ? "Gelen İrsaliye" : "Sevk İrsaliyesi";
            txtBaslik.Text = $"📋 {tip} Detayları";
            txtBilgi.Text = $"İrsaliye No: {_irsaliye.IrsaliyeNo} | Bayi: {_irsaliye.Bayi?.BayiAdi ?? "Bilinmiyor"} | Tarih: {_irsaliye.IrsaliyeTarihi:dd.MM.yyyy} | Durum: {_irsaliye.Durum}";
            
            dgDetaylar.ItemsSource = _irsaliye.Detaylar;

            // Sadece sevk irsaliyesi için PDF butonu göster
            if (_irsaliye.IrsaliyeTipi == "SEVK")
            {
                btnPdfOlustur.Visibility = Visibility.Visible;
            }
            else
            {
                btnPdfOlustur.Visibility = Visibility.Collapsed;
            }
        }

        private async void BtnPdfOlustur_Click(object sender, RoutedEventArgs e)
        {
            if (_irsaliye.Detaylar == null || _irsaliye.Detaylar.Count == 0)
            {
                MessageBox.Show("İrsaliye detayları bulunamadı!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            btnPdfOlustur.IsEnabled = false;
            var (basarili, mesaj, dosyaYolu) = await _pdfService.SevkIrsaliyesiPdfOlusturAsync(_irsaliye, _irsaliye.Detaylar);
            btnPdfOlustur.IsEnabled = true;

            if (basarili && !string.IsNullOrEmpty(dosyaYolu))
            {
                var result = MessageBox.Show($"{mesaj}\n\nDosyayı açmak ister misiniz?", "Başarılı", 
                    MessageBoxButton.YesNo, MessageBoxImage.Information);
                
                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = dosyaYolu,
                            UseShellExecute = true
                        });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Dosya açılamadı: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show(mesaj, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

