using System.Windows;
using System.Windows.Media;
using OvrikaStokTakip.Models;
using OvrikaStokTakip.DAL;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiPasifWindow : Window
    {
        private readonly Bayi _bayi;
        private readonly BayiRepository _bayiRepository;
        public bool Onaylandi { get; private set; } = false;

        public BayiPasifWindow(Bayi bayi)
        {
            InitializeComponent();
            _bayi = bayi;
            _bayiRepository = new BayiRepository();
            
            ConfigureUI();
        }

        private void ConfigureUI()
        {
            if (_bayi.Aktif)
            {
                // Aktif bayi → Pasif yapma ekranı
                Title = "Bayi Pasif Yap";
                txtBaslik.Text = "Bayi Pasif Yap";
                txtBaslik.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53935"));
                txtIcon.Text = "⚠️";
                iconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEBEE"));
                
                txtMesaj.Inlines.Clear();
                txtMesaj.Inlines.Add(new System.Windows.Documents.Run(_bayi.BayiAdi) 
                { 
                    FontWeight = FontWeights.SemiBold, 
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#673AB7"))
                });
                txtMesaj.Inlines.Add(new System.Windows.Documents.Run(" adlı bayiyi pasif yapmak istediğinize emin misiniz?"));
                
                txtBilgi.Text = "ℹ️  Pasif bayiler listede görünmeye devam eder ancak işlem yapılamaz.";
                infoBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EDE7F6"));
                
                btnDurumDegistir.Content = "🚫 Pasif Yap";
                btnDurumDegistir.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E53935"));
            }
            else
            {
                // Pasif bayi → Aktif yapma ekranı
                Title = "Bayi Aktif Yap";
                txtBaslik.Text = "Bayi Aktif Yap";
                txtBaslik.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#388E3C"));
                txtIcon.Text = "✅";
                iconBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9"));
                
                txtMesaj.Inlines.Clear();
                txtMesaj.Inlines.Add(new System.Windows.Documents.Run(_bayi.BayiAdi) 
                { 
                    FontWeight = FontWeights.SemiBold, 
                    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#673AB7"))
                });
                txtMesaj.Inlines.Add(new System.Windows.Documents.Run(" adlı bayiyi tekrar aktif yapmak istediğinize emin misiniz?"));
                
                txtBilgi.Text = "ℹ️  Aktif edilen bayi ile tekrar işlem yapılabilir.";
                infoBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9"));
                
                btnDurumDegistir.Content = "✅ Aktif Yap";
                btnDurumDegistir.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#388E3C"));
            }
        }

        private async void BtnDurumDegistir_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                bool result;
                if (_bayi.Aktif)
                {
                    // Aktif → Pasif
                    result = await _bayiRepository.BayiSilAsync(_bayi.BayiId);
                }
                else
                {
                    // Pasif → Aktif
                    result = await _bayiRepository.BayiAktifEtAsync(_bayi.BayiId);
                }

                if (result)
                {
                    Onaylandi = true;
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show("İşlem sırasında bir hata oluştu.", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
