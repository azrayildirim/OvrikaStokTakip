using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class AdminWindow : Window
    {
        private readonly Kullanici _kullanici;

        public AdminWindow(Kullanici kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici;
            txtKullaniciAdi.Text = $"👤 {kullanici.KullaniciAdi}";
        }

        private void BtnStokKarti_Click(object sender, RoutedEventArgs e)
        {
            var stokKartiYonetimWindow = new StokKartiYonetimWindow();
            stokKartiYonetimWindow.Owner = this;
            stokKartiYonetimWindow.ShowDialog();
        }

        private void BtnBayiYonetim_Click(object sender, RoutedEventArgs e)
        {
            var bayiYonetimWindow = new BayiYonetimWindow();
            bayiYonetimWindow.Owner = this;
            bayiYonetimWindow.ShowDialog();
        }

        private void BtnKullaniciYonetim_Click(object sender, RoutedEventArgs e)
        {
            var kullaniciYonetimWindow = new KullaniciYonetimWindow();
            kullaniciYonetimWindow.Owner = this;
            kullaniciYonetimWindow.ShowDialog();
        }

        private void BtnGelenIrsaliye_Click(object sender, RoutedEventArgs e)
        {
            var gelenIrsaliyeWindow = new GelenIrsaliyeWindow();
            gelenIrsaliyeWindow.Owner = this;
            gelenIrsaliyeWindow.ShowDialog();
        }

        private void BtnSevkIrsaliyesi_Click(object sender, RoutedEventArgs e)
        {
            var sevkIrsaliyesiWindow = new SevkIrsaliyesiWindow();
            sevkIrsaliyesiWindow.Owner = this;
            sevkIrsaliyesiWindow.ShowDialog();
        }

        private void BtnIrsaliyeListesi_Click(object sender, RoutedEventArgs e)
        {
            var irsaliyeListesiWindow = new IrsaliyeListesiWindow(_kullanici);
            irsaliyeListesiWindow.Owner = this;
            irsaliyeListesiWindow.ShowDialog();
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

        private void BtnStogaAlim_Click(object sender, RoutedEventArgs e)
        {
            var stogaAlimWindow = new StogaAlimWindow(_kullanici);
            stogaAlimWindow.Owner = this;
            stogaAlimWindow.Show();
        }
    }
}
