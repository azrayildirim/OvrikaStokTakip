using System.Windows;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiWindow : Window
    {
        private readonly Kullanici _kullanici;

        public BayiWindow(Kullanici kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici;
            txtKullaniciAdi.Text = $"Hoş geldiniz, {kullanici.KullaniciAdi}";
        }

        private void BtnBayiStok_Click(object sender, RoutedEventArgs e)
        {
            if (_kullanici.BayiId == null)
            {
                MessageBox.Show("Kullanıcınızın bir bayisi bulunmamaktadır.", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var bayiStokWindow = new BayiStokWindow();
            // Bayi ID'yi otomatik seç
            bayiStokWindow.Loaded += (s, args) =>
            {
                if (bayiStokWindow.cmbBayi.ItemsSource is System.Collections.IEnumerable items)
                {
                    foreach (Bayi bayi in items)
                    {
                        if (bayi.BayiId == _kullanici.BayiId)
                        {
                            bayiStokWindow.cmbBayi.SelectedItem = bayi;
                            break;
                        }
                    }
                }
            };
            bayiStokWindow.Owner = this;
            bayiStokWindow.ShowDialog();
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

