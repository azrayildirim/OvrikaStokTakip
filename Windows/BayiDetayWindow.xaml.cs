using OvrikaStokTakip.Models;
using System.Windows;
using System.Windows.Media;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiDetayWindow : Window
    {
        public BayiDetayWindow(Bayi bayi)
        {
            InitializeComponent();
            LoadBayiData(bayi);
        }

        private void LoadBayiData(Bayi bayi)
        {
            txtBaslik.Text = bayi.BayiAdi;
            txtBayiAdi.Text = bayi.BayiAdi;
            txtVergiNo.Text = string.IsNullOrEmpty(bayi.VergiNo) ? "-" : bayi.VergiNo;
            txtVergiDairesi.Text = string.IsNullOrEmpty(bayi.VergiDairesi) ? "-" : bayi.VergiDairesi;
            txtTicaretSicilNo.Text = string.IsNullOrEmpty(bayi.TicaretSicilNo) ? "-" : bayi.TicaretSicilNo;
            txtMernisNo.Text = string.IsNullOrEmpty(bayi.MernisNo) ? "-" : bayi.MernisNo;
            txtTelefon.Text = string.IsNullOrEmpty(bayi.Telefon) ? "-" : bayi.Telefon;
            txtFax.Text = string.IsNullOrEmpty(bayi.Fax) ? "-" : bayi.Fax;
            txtEmail.Text = string.IsNullOrEmpty(bayi.Email) ? "-" : bayi.Email;
            txtWebSitesi.Text = string.IsNullOrEmpty(bayi.WebSitesi) ? "-" : bayi.WebSitesi;
            txtAdres.Text = string.IsNullOrEmpty(bayi.Adres) ? "-" : bayi.Adres;
            txtKayitTarihi.Text = bayi.OlusturmaTarihi.HasValue 
                ? bayi.OlusturmaTarihi.Value.ToString("dd.MM.yyyy HH:mm") 
                : "-";

            // Durum renklendirme
            if (bayi.Aktif)
            {
                txtDurum.Text = "✅ Aktif";
                txtDurum.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#388E3C"));
            }
            else
            {
                txtDurum.Text = "❌ Pasif";
                txtDurum.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D32F2F"));
            }
        }
    }
}
