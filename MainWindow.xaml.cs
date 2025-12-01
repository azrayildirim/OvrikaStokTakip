using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Windows;

namespace OvrikaStokTakip
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly IAuthenticationService _authenticationService;

        public MainWindow()
        {
            InitializeComponent();
            
            // Dependency Injection yerine basit bağımlılık oluşturma
            var kullaniciRepository = new KullaniciRepository();
            _authenticationService = new AuthenticationService(kullaniciRepository);
        }

        private async void GirisYap_Click(object sender, RoutedEventArgs e)
        {
            string kullaniciAdi = txtKullaniciAdi.Text.Trim();
            string sifre = txtSifre.Password;

            // UI'ı devre dışı bırak
            btnGiris.IsEnabled = false;
            btnGiris.Content = "⏳ Giriş yapılıyor...";
            txtKullaniciAdi.IsEnabled = false;
            txtSifre.IsEnabled = false;

            try
            {
                var (basarili, kullanici, mesaj) = await _authenticationService.GirisYapAsync(kullaniciAdi, sifre);

                if (basarili && kullanici != null)
                {
                    // Rol bazlı yönlendirme
                    Window? yonlendirilecekEkran = null;

                    switch (kullanici.RolId)
                    {
                        case 1: // Admin
                            yonlendirilecekEkran = new AdminWindow(kullanici);
                            break;
                        case 2: // Depo
                            yonlendirilecekEkran = new DepoWindow(kullanici);
                            break;
                        case 3: // Bayi
                            yonlendirilecekEkran = new BayiWindow(kullanici);
                            break;
                        default:
                            MessageBox.Show("Kullanıcının geçerli bir rolü bulunmamaktadır.", "Hata", 
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                            break;
                    }

                    if (yonlendirilecekEkran != null)
                    {
                        yonlendirilecekEkran.Show();
                        this.Close();
                    }
                }
                else
                {
                    MessageBox.Show(mesaj, "Giriş Hatası", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    
                    txtSifre.Password = string.Empty;
                    txtSifre.Focus();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bir hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                // UI'ı tekrar etkinleştir
                btnGiris.IsEnabled = true;
                btnGiris.Content = "🚀 GİRİŞ YAP";
                txtKullaniciAdi.IsEnabled = true;
                txtSifre.IsEnabled = true;
            }
        }

        private void TxtSifre_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                GirisYap_Click(sender, e);
            }
        }
    }
}