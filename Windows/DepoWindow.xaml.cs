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
            txtKullaniciAdi.Text = $"Hoş geldiniz, {kullanici.KullaniciAdi}";
        }

        private void BtnGelenIrsaliye_Click(object sender, RoutedEventArgs e)
        {
            var gelenIrsaliyeWindow = new GelenIrsaliyeWindow();
            gelenIrsaliyeWindow.Owner = this;
            gelenIrsaliyeWindow.ShowDialog();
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

