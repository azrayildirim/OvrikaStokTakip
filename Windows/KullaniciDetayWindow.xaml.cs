using System.Windows;
using System.Windows.Media;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class KullaniciDetayWindow : Window
    {
        public KullaniciDetayWindow(Kullanici kullanici)
        {
            InitializeComponent();
            LoadKullaniciData(kullanici);
        }

        private void LoadKullaniciData(Kullanici kullanici)
        {
            txtBaslik.Text = kullanici.AdSoyad ?? kullanici.KullaniciAdi ?? "Kullanıcı Detayı";
            txtAdSoyad.Text = string.IsNullOrEmpty(kullanici.AdSoyad) ? "-" : kullanici.AdSoyad;
            txtKullaniciAdi.Text = kullanici.KullaniciAdi ?? "-";
            txtTelefon.Text = string.IsNullOrEmpty(kullanici.Telefon) ? "-" : kullanici.Telefon;
            txtEposta.Text = string.IsNullOrEmpty(kullanici.Eposta) ? "-" : kullanici.Eposta;
            txtBayiAdi.Text = string.IsNullOrEmpty(kullanici.BayiAdi) ? "-" : kullanici.BayiAdi;
            
            // Oluşturulma tarihi
            txtOlusturulmaTarihi.Text = kullanici.OlusturulmaTarihi.HasValue 
                ? kullanici.OlusturulmaTarihi.Value.ToString("dd.MM.yyyy HH:mm") 
                : "-";
            
            // Son login
            txtSonLogin.Text = kullanici.SonLoginTarihSaat.HasValue 
                ? kullanici.SonLoginTarihSaat.Value.ToString("dd.MM.yyyy HH:mm") 
                : "-";

            // Durum
            if (kullanici.Aktif)
            {
                txtDurum.Text = "✅ Aktif";
                txtDurum.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#388E3C"));
            }
            else
            {
                txtDurum.Text = "❌ Pasif";
                txtDurum.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D32F2F"));
            }

            // Rol bilgisi ve renklendirme
            switch (kullanici.RolId)
            {
                case 1:
                    txtRol.Text = "⚡ Admin";
                    txtRol.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
                    rolBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFEBEE"));
                    break;
                case 2:
                    txtRol.Text = "📦 Depo";
                    txtRol.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1976D2"));
                    rolBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E3F2FD"));
                    break;
                case 3:
                    txtRol.Text = "🏪 Bayi";
                    txtRol.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"));
                    rolBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8F5E9"));
                    break;
                default:
                    txtRol.Text = "Bilinmiyor";
                    txtRol.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#757575"));
                    rolBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F5F5F5"));
                    break;
            }
        }
    }
}
