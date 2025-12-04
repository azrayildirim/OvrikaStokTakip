using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiWindow : Window
    {
        private readonly Kullanici _kullanici;
        private readonly IBayiRepository _bayiRepository;
        private readonly IKullaniciRepository _kullaniciRepository;
        private Bayi? _bayi;

        public BayiWindow(Kullanici kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici;
            _bayiRepository = new BayiRepository();
            _kullaniciRepository = new KullaniciRepository();
            
            Loaded += BayiWindow_Loaded;
        }

        private async void BayiWindow_Loaded(object sender, RoutedEventArgs e)
        {
            txtKullaniciAdi.Text = $"👤 {_kullanici.KullaniciAdi}";
            
            // Bayi bilgilerini yükle
            if (_kullanici.BayiId.HasValue)
            {
                _bayi = await _bayiRepository.BayiIdIleGetirAsync(_kullanici.BayiId.Value);
            }
        }

        private void BtnBayiStok_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.BayiId == null)
            {
                MessageBox.Show("Kullanıcınızın bir bayisi bulunmamaktadır.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var bayiAdi = _bayi?.BayiAdi ?? "Bayi";
            var bayiStokWindow = new BayiStokWindow(_kullanici.BayiId.Value, bayiAdi);
            bayiStokWindow.Owner = this;
            bayiStokWindow.ShowDialog();
        }

        private void BtnSevkIrsaliyeleri_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.BayiId == null)
            {
                MessageBox.Show("Kullanıcınızın bir bayisi bulunmamaktadır.", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Sadece kendi bayisine ait SEVK irsaliyelerini göster
          
        }

        private void BtnFaturalarim_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.BayiId == null)
            {
                MessageBox.Show("Kullanıcınızın bir bayisi bulunmamaktadır.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Sadece kendi bayisine ait giriş faturalarını göster
            var bayiFaturaListesiWindow = new BayiFaturaListesiWindow(_kullanici.BayiId.Value);
            bayiFaturaListesiWindow.Owner = this;
            bayiFaturaListesiWindow.ShowDialog();
        }

        private void BtnCikisFaturalarim_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.BayiId == null)
            {
                MessageBox.Show("Kullanıcınızın bir bayisi bulunmamaktadır.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Sadece kendi bayisine ait çıkış faturalarını göster
            var bayiCikisFaturaListesiWindow = new BayiCikisFaturaListesiWindow(_kullanici.BayiId.Value);
            bayiCikisFaturaListesiWindow.Owner = this;
            bayiCikisFaturaListesiWindow.ShowDialog();
        }

        private async void BtnBayiBilgileri_Click(object sender, RoutedEventArgs e)
        {
            if (_bayi == null)
            {
                MessageBox.Show("Bayi bilgileri yüklenemedi.", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var bayiDetayWindow = new BayiDetayWindow(_bayi);
            bayiDetayWindow.Owner = this;
            bayiDetayWindow.ShowDialog();
        }

        private async void BtnKullaniciBilgileri_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Kullanıcı bilgilerini yeniden yükle
                var kullanici = await _kullaniciRepository.KullaniciIdIleGetirAsync(_kullanici.KullaniciId ?? 0);
                if (kullanici == null)
                {
                    MessageBox.Show("Kullanıcı bilgileri bulunamadı.", "Hata", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var kullaniciDetayWindow = new KullaniciDetayWindow(kullanici);
                kullaniciDetayWindow.Owner = this;
                kullaniciDetayWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kullanıcı bilgileri yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnSifreDegistir_Click(object sender, RoutedEventArgs e)
        {
            var sifreDegistirWindow = new SifreDegistirWindow(_kullanici);
            sifreDegistirWindow.Owner = this;
            sifreDegistirWindow.ShowDialog();
        }

        private void BtnCikis_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Çıkış yapmak istediğinize emin misiniz?", 
                "Çıkış", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var mainWindow = new MainWindow();
                mainWindow.Show();
                this.Close();
            }
        }
    }
}

