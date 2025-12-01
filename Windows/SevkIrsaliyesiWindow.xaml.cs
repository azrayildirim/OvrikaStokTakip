using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class SevkIrsaliyesiWindow : Window
    {
        private readonly IIrsaliyeService _irsaliyeService;
        private readonly IBayiRepository _bayiRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private ObservableCollection<SevkDetayViewModel> _detaylar;
        private ObservableCollection<Bayi> _bayiler;
        private ObservableCollection<BayiStok> _bayiStoklar;

        public SevkIrsaliyesiWindow()
        {
            InitializeComponent();
            _irsaliyeService = new IrsaliyeService(
                new IrsaliyeRepository(),
                new BayiStokRepository(),
                new StokKartiRepository(),
                new StokHareketRepository());
            _bayiRepository = new BayiRepository();
            _bayiStokRepository = new BayiStokRepository();
            
            _detaylar = new ObservableCollection<SevkDetayViewModel>();
            _bayiler = new ObservableCollection<Bayi>();
            _bayiStoklar = new ObservableCollection<BayiStok>();
            
            dgDetaylar.ItemsSource = _detaylar;
            cmbBayi.ItemsSource = _bayiler;
            this.DataContext = this;
            
            dpIrsaliyeTarihi.SelectedDate = DateTime.Today;
            txtIrsaliyeNo.IsReadOnly = true;
            LoadBayiler();
            LoadNextInvoiceNumber();
        }

        public ObservableCollection<BayiStok> BayiStoklar => _bayiStoklar;

        private async Task LoadNextInvoiceNumber()
        {
            try
            {
                var irsaliyeRepo = new IrsaliyeRepository();
                var nextNo = await irsaliyeRepo.SonrakiIrsaliyeNoGetirAsync("SEVK");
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
                
                // Ana Depo seçeneğini ekle
                var anaDepo = new Bayi { BayiId = 0, BayiAdi = "Ana Depo" };
                _bayiler.Add(anaDepo);
                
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

        private async void CmbBayi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbBayi.SelectedItem is Bayi secilenBayi)
            {
                if (secilenBayi.BayiId == 0) // Ana Depo
                {
                    await LoadAnaDepoStoklari();
                }
                else // Bayi
                {
                    await LoadBayiStoklari(secilenBayi.BayiId);
                }
            }
            else
            {
                _bayiStoklar.Clear();
            }
        }

        private async Task LoadAnaDepoStoklari()
        {
            try
            {
                // Ana depo stoğunu stok_kartlari tablosundan çek
                var stokKartiRepo = new StokKartiRepository();
                var tumStoklar = await stokKartiRepo.TumStokKartlariniGetirAsync();
                
                _bayiStoklar.Clear();
                foreach (var stokKarti in tumStoklar.Where(s => s.StokMiktari > 0))
                {
                    // BayiStok formatına dönüştür (UI uyumluluğu için)
                    _bayiStoklar.Add(new BayiStok
                    {
                        BayiStokId = 0,
                        BayiId = 0,
                        StokKartiId = stokKarti.StokKartiId,
                        Miktar = stokKarti.StokMiktari,
                        StokKarti = stokKarti
                    });
                }

                if (_bayiStoklar.Count == 0)
                {
                    MessageBox.Show("Ana depo stoğunda ürün bulunmamaktadır.", "Bilgi",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ana depo stokları yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadBayiStoklari(int bayiId)
        {
            try
            {
                var stoklar = await _bayiStokRepository.BayiStoklariniGetirAsync(bayiId);
                _bayiStoklar.Clear();
                foreach (var stok in stoklar.Where(s => s.Miktar > 0)) // Sadece stoku olanları göster
                {
                    _bayiStoklar.Add(stok);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi stokları yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnDetayEkle_Click(object sender, RoutedEventArgs e)
        {
            if (cmbBayi.SelectedItem == null)
            {
                MessageBox.Show("Önce bayi seçiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (_bayiStoklar.Count == 0)
            {
                MessageBox.Show("Bu bayinin stokunda ürün bulunmamaktadır.", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var ilkStok = _bayiStoklar.FirstOrDefault();
            _detaylar.Add(new SevkDetayViewModel
            {
                BayiStok = _bayiStoklar.FirstOrDefault(),
                Miktar = 1
            });
        }

        private void BtnDetaySil_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is SevkDetayViewModel detay)
            {
                _detaylar.Remove(detay);
            }
        }

        private void CmbStokKarti_Loaded(object sender, RoutedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            if (comboBox != null && comboBox.ItemsSource == null)
            {
                comboBox.ItemsSource = _bayiStoklar;
            }
        }

        private void CmbStokKarti_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var comboBox = sender as ComboBox;
            if (comboBox?.DataContext is SevkDetayViewModel detay && comboBox.SelectedItem is BayiStok secilenStok)
            {
                detay.BayiStok = secilenStok;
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
                if (detay.BayiStok == null)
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

                if (detay.Miktar > detay.MevcutMiktar)
                {
                    MessageBox.Show($"{detay.BayiStok.StokKarti.StokAdi} için yeterli stok yok! (Mevcut: {detay.MevcutMiktar}, İstenen: {detay.Miktar})", 
                        "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }

            try
            {
                var bayi = cmbBayi.SelectedItem as Bayi;
                
                // İrsaliye numarasını yenile (çakışmayı önlemek için)
                var irsaliyeRepo = new IrsaliyeRepository();
                var yeniNo = await irsaliyeRepo.SonrakiIrsaliyeNoGetirAsync("SEVK");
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
                    StokKartiId = d.BayiStok!.StokKartiId,
                    Miktar = d.Miktar
                }).ToList();

                btnKaydet.IsEnabled = false;
                var (basarili, mesaj, irsaliyeId) = await _irsaliyeService.SevkIrsaliyesiOlusturAsync(irsaliye, detaylar);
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

    public class SevkDetayViewModel
    {
        public BayiStok? BayiStok { get; set; }
        public int Miktar { get; set; } = 1;
        public int MevcutMiktar => BayiStok?.Miktar ?? 0;
    }
}
