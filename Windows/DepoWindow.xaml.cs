using System.Windows;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class DepoWindow : Window
    {
        private readonly Kullanici _kullanici;

        public DepoWindow(Kullanici kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici;
            txtKullaniciAdi.Text = $"👤 {kullanici.KullaniciAdi}";
        }

        private void BtnStogaAlim_Click(object sender, RoutedEventArgs e)
        {
            var stogaAlimWindow = new StogaAlimWindow(_kullanici);
            stogaAlimWindow.Owner = this;
            stogaAlimWindow.Show();
        }

        private void BtnStoktanCikis_Click(object sender, RoutedEventArgs e)
        {
            var stoktanCikisAlimWindow = new StoktanCikisAlimWindow(_kullanici);
            stoktanCikisAlimWindow.Owner = this;
            stoktanCikisAlimWindow.Show();
        }

        private void BtnStokListesi_Click(object sender, RoutedEventArgs e)
        {
            var stokListesiWindow = new StokListesiWindow();
            stokListesiWindow.Owner = this;
            stokListesiWindow.ShowDialog();
        }

        private void BtnGirisIrsaliyeleri_Click(object sender, RoutedEventArgs e)
        {
            var faturaListesiWindow = new FaturaListesiWindow();
            faturaListesiWindow.Owner = this;
            faturaListesiWindow.ShowDialog();
        }

        private void BtnCikisIrsaliyeleri_Click(object sender, RoutedEventArgs e)
        {
            var cikisFaturaListesiWindow = new CikisFaturaListesiWindow();
            cikisFaturaListesiWindow.Owner = this;
            cikisFaturaListesiWindow.ShowDialog();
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
