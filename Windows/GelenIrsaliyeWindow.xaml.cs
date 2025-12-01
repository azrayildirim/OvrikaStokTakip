using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class GelenIrsaliyeWindow : Window
    {
        private readonly IIrsaliyeService _irsaliyeService;
        private readonly IBayiRepository _bayiRepository;
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IPdfIrsaliyeService _pdfIrsaliyeService;
        private ObservableCollection<IrsaliyeDetayViewModel> _detaylar;
        private ObservableCollection<Bayi> _bayiler;
        private ObservableCollection<StokKarti> _mevcutStoklar;

        public GelenIrsaliyeWindow()
        {
            InitializeComponent();
            _irsaliyeService = new IrsaliyeService(
                new IrsaliyeRepository(),
                new BayiStokRepository(),
                new StokKartiRepository(),
                new StokHareketRepository());
            _bayiRepository = new BayiRepository();
            _stokKartiRepository = new StokKartiRepository();
            _pdfIrsaliyeService = new PdfIrsaliyeService();
            
            _detaylar = new ObservableCollection<IrsaliyeDetayViewModel>();
            _bayiler = new ObservableCollection<Bayi>();
            _mevcutStoklar = new ObservableCollection<StokKarti>();
            
            dgDetaylar.ItemsSource = _detaylar;
            cmbBayi.ItemsSource = _bayiler;
            this.DataContext = this;
            
            dpIrsaliyeTarihi.SelectedDate = DateTime.Today;
            txtIrsaliyeNo.IsReadOnly = true;
            LoadBayiler();
            LoadStokKartlari();
            LoadNextInvoiceNumber();
        }

        public ObservableCollection<StokKarti> MevcutStoklar => _mevcutStoklar;

        private async Task LoadNextInvoiceNumber()
        {
            try
            {
                var irsaliyeRepo = new IrsaliyeRepository();
                var nextNo = await irsaliyeRepo.SonrakiIrsaliyeNoGetirAsync("GELEN");
                txtIrsaliyeNo.Text = nextNo;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"İrsaliye numarası yüklenirken hata: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtIrsaliyeNo.Text = "1";
            }
        }

        private async void LoadBayiler()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                _bayiler.Clear();
                foreach (var bayi in bayiler)
                {
                    _bayiler.Add(bayi);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayiler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadStokKartlari()
        {
            try
            {
                var stoklar = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                _mevcutStoklar.Clear();
                foreach (var stok in stoklar)
                {
                    _mevcutStoklar.Add(stok);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartları yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDetayEkle_Click(object sender, RoutedEventArgs e)
        {
            if (_mevcutStoklar.Count == 0)
            {
                MessageBox.Show("Stok kartı bulunmamaktadır.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _detaylar.Add(new IrsaliyeDetayViewModel
            {
                StokKarti = _mevcutStoklar.FirstOrDefault(),
                Miktar = 1
            });
        }

        private void BtnDetaySil_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is IrsaliyeDetayViewModel detay)
            {
                _detaylar.Remove(detay);
            }
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (cmbBayi.SelectedItem == null)
            {
                MessageBox.Show("Bayi seçiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbBayi.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtIrsaliyeNo.Text))
            {
                MessageBox.Show("İrsaliye no boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtIrsaliyeNo.Focus();
                return;
            }

            if (dpIrsaliyeTarihi.SelectedDate == null)
            {
                MessageBox.Show("İrsaliye tarihi seçiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_detaylar.Count == 0)
            {
                MessageBox.Show("En az bir ürün eklemelisiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Detayları kontrol et
            foreach (var detay in _detaylar)
            {
                if (detay.StokKarti == null)
                {
                    MessageBox.Show("Tüm satırlarda stok kartı seçilmelidir!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (detay.Miktar <= 0)
                {
                    MessageBox.Show("Miktar 0'dan büyük olmalıdır!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            try
            {
                var bayi = cmbBayi.SelectedItem as Bayi;
                
                // İrsaliye numarasını yenile (çakışmayı önlemek için)
                var irsaliyeRepo = new IrsaliyeRepository();
                var yeniNo = await irsaliyeRepo.SonrakiIrsaliyeNoGetirAsync("GELEN");
                txtIrsaliyeNo.Text = yeniNo;
                
                var irsaliye = new Irsaliye
                {
                    IrsaliyeNo = txtIrsaliyeNo.Text.Trim(),
                    BayiId = bayi!.BayiId,
                    IrsaliyeTarihi = dpIrsaliyeTarihi.SelectedDate.Value,
                    OlusturmaTarihi = DateTime.Now
                };

                var detaylar = _detaylar.Select(d => new IrsaliyeDetay
                {
                    StokKartiId = d.StokKarti!.StokKartiId,
                    Miktar = d.Miktar,
                    SiparisNumarasi = d.SiparisNumarasi,
                    BildirimNo = d.BildirimNo,
                    SapBelgeNo = d.SapBelgeNo
                }).ToList();

                btnKaydet.IsEnabled = false;
                var (basarili, mesaj, irsaliyeId) = await _irsaliyeService.GelenIrsaliyeOlusturAsync(irsaliye, detaylar);
                btnKaydet.IsEnabled = true;

                if (basarili)
                {
                    MessageBox.Show(mesaj, "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // Formu temizle
                    _detaylar.Clear();
                    
                    // Yeni irsaliye numarasını yükle
                    await LoadNextInvoiceNumber();
                }
                else
                {
                    MessageBox.Show(mesaj, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Npgsql.PostgresException ex) when (ex.SqlState == "23505")
            {
                btnKaydet.IsEnabled = true;
                MessageBox.Show($"Bu irsaliye numarası zaten kullanılmış: {txtIrsaliyeNo.Text}. Lütfen farklı bir irsaliye numarası giriniz.", 
                    "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                
                // Yeni numara yükle
                await LoadNextInvoiceNumber();
                txtIrsaliyeNo.Focus();
                txtIrsaliyeNo.SelectAll();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                btnKaydet.IsEnabled = true;
            }
        }

        private void CmbStokKarti_Loaded(object sender, RoutedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            if (comboBox != null && comboBox.ItemsSource == null)
            {
                comboBox.ItemsSource = _mevcutStoklar;
            }
        }

        private async void BtnPdfYukle_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "PDF Dosyaları (*.pdf)|*.pdf|Tüm Dosyalar (*.*)|*.*",
                Title = "İrsaliye PDF Dosyası Seçin"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                // Önce bayi seçilmiş mi kontrol et
                if (cmbBayi.SelectedItem == null)
                {
                    MessageBox.Show("PDF yüklemeden önce lütfen bayi seçiniz!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                try
                {
                    // Önce görsel seçim penceresi
                    var gorselSecimWindow = new PdfGorselSecimWindow(openFileDialog.FileName);
                    if (gorselSecimWindow.ShowDialog() != true || gorselSecimWindow.SecilenVeri == null)
                    {
                        return; // Kullanıcı iptal etti veya veri yok
                    }

                    var pdfVeri = gorselSecimWindow.SecilenVeri;

                    // PDF önizleme penceresini aç (ham veri ile)
                    var onizlemeWindow = new PdfOnizlemeWindow(pdfVeri, _mevcutStoklar);
                    if (onizlemeWindow.ShowDialog() == true)
                    {
                        // PDF'den çekilen verileri forma doldur
                        if (!string.IsNullOrEmpty(pdfVeri.IrsaliyeNo))
                        {
                            txtIrsaliyeNo.Text = pdfVeri.IrsaliyeNo;
                        }

                        if (pdfVeri.IrsaliyeTarihi.HasValue)
                        {
                            dpIrsaliyeTarihi.SelectedDate = pdfVeri.IrsaliyeTarihi.Value;
                        }

                        // Bayi adına göre bayi seç
                        if (!string.IsNullOrEmpty(pdfVeri.BayiAdi))
                        {
                            var bayiAdiLower = pdfVeri.BayiAdi.ToLower();
                            var eslesenBayi = _bayiler.FirstOrDefault(b => 
                                b.BayiAdi.ToLower().Contains(bayiAdiLower) ||
                                bayiAdiLower.Contains(b.BayiAdi.ToLower()));
                            
                            if (eslesenBayi != null)
                            {
                                cmbBayi.SelectedItem = eslesenBayi;
                            }
                        }

                        // Seçilen satırları DataGrid'e ekle
                        _detaylar.Clear();
                        foreach (var seciliSatir in onizlemeWindow.SecilenSatirlar)
                        {
                            _detaylar.Add(new IrsaliyeDetayViewModel
                            {
                                StokKarti = seciliSatir.EslesmisStokKarti,
                                Miktar = seciliSatir.Miktar,
                                SiparisNumarasi = seciliSatir.SiparisNumarasi,
                                BildirimNo = seciliSatir.BildirimNo,
                                SapBelgeNo = seciliSatir.SapBelgeNo
                            });
                        }

                        MessageBox.Show($"{onizlemeWindow.SecilenSatirlar.Count} adet ürün aktarıldı.", 
                            "PDF Yükleme", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"PDF yükleme hatası: {ex.Message}", "Hata", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    btnPdfYukle.IsEnabled = true;
                }
            }
        }

        private void TxtIrsaliyeNo_PreviewTextInput(object sender, System.Windows.Input.TextCompositionEventArgs e)
        {
            // Sadece rakam girişine izin ver
            e.Handled = !System.Text.RegularExpressions.Regex.IsMatch(e.Text, "^[0-9]+$");
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }

    public class IrsaliyeDetayViewModel
    {
        public StokKarti? StokKarti { get; set; }
        public int Miktar { get; set; } = 1;
        public string? SiparisNumarasi { get; set; }
        public string? BildirimNo { get; set; }
        public string? SapBelgeNo { get; set; }
    }
}

