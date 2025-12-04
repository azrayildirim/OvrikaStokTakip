using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using System.Windows;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiFormWindow : Window
    {
        private readonly IBayiRepository _bayiRepository;
        private readonly Bayi? _bayi;

        public BayiFormWindow()
        {
            InitializeComponent();
            _bayiRepository = new BayiRepository();
        }

        public BayiFormWindow(Bayi bayi) : this()
        {
            _bayi = bayi;
            txtBaslik.Text = "✏️ Bayi Düzenle";
            txtBayiAdi.Text = bayi.BayiAdi;
            txtVergiNo.Text = bayi.VergiNo ?? string.Empty;
            txtVergiDairesi.Text = bayi.VergiDairesi ?? string.Empty;
            txtTicaretSicilNo.Text = bayi.TicaretSicilNo ?? string.Empty;
            txtMernisNo.Text = bayi.MernisNo ?? string.Empty;
            txtWebSitesi.Text = bayi.WebSitesi ?? string.Empty;
            txtTelefon.Text = bayi.Telefon ?? string.Empty;
            txtFax.Text = bayi.Fax ?? string.Empty;
            txtEmail.Text = bayi.Email ?? string.Empty;
            txtAdres.Text = bayi.Adres ?? string.Empty;
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBayiAdi.Text))
            {
                MessageBox.Show("Bayi adı boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtBayiAdi.Focus();
                return;
            }

            try
            {
                if (_bayi == null)
                {
                    // Yeni bayi ekle
                    var yeniBayi = new Bayi
                    {
                        BayiAdi = txtBayiAdi.Text.Trim(),
                        VergiNo = string.IsNullOrWhiteSpace(txtVergiNo.Text) ? null : txtVergiNo.Text.Trim(),
                        VergiDairesi = string.IsNullOrWhiteSpace(txtVergiDairesi.Text) ? null : txtVergiDairesi.Text.Trim(),
                        TicaretSicilNo = string.IsNullOrWhiteSpace(txtTicaretSicilNo.Text) ? null : txtTicaretSicilNo.Text.Trim(),
                        MernisNo = string.IsNullOrWhiteSpace(txtMernisNo.Text) ? null : txtMernisNo.Text.Trim(),
                        WebSitesi = string.IsNullOrWhiteSpace(txtWebSitesi.Text) ? null : txtWebSitesi.Text.Trim(),
                        Telefon = string.IsNullOrWhiteSpace(txtTelefon.Text) ? null : txtTelefon.Text.Trim(),
                        Fax = string.IsNullOrWhiteSpace(txtFax.Text) ? null : txtFax.Text.Trim(),
                        Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim(),
                        Adres = string.IsNullOrWhiteSpace(txtAdres.Text) ? null : txtAdres.Text.Trim(),
                        Aktif = true,
                        OlusturmaTarihi = DateTime.Now
                    };

                    btnKaydet.IsEnabled = false;
                    var bayiId = await _bayiRepository.BayiEkleAsync(yeniBayi);
                    btnKaydet.IsEnabled = true;

                    MessageBox.Show($"Bayi başarıyla eklendi!\nBayi ID: {bayiId}", 
                        "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Bayi güncelle
                    _bayi.BayiAdi = txtBayiAdi.Text.Trim();
                    _bayi.VergiNo = string.IsNullOrWhiteSpace(txtVergiNo.Text) ? null : txtVergiNo.Text.Trim();
                    _bayi.VergiDairesi = string.IsNullOrWhiteSpace(txtVergiDairesi.Text) ? null : txtVergiDairesi.Text.Trim();
                    _bayi.TicaretSicilNo = string.IsNullOrWhiteSpace(txtTicaretSicilNo.Text) ? null : txtTicaretSicilNo.Text.Trim();
                    _bayi.MernisNo = string.IsNullOrWhiteSpace(txtMernisNo.Text) ? null : txtMernisNo.Text.Trim();
                    _bayi.WebSitesi = string.IsNullOrWhiteSpace(txtWebSitesi.Text) ? null : txtWebSitesi.Text.Trim();
                    _bayi.Telefon = string.IsNullOrWhiteSpace(txtTelefon.Text) ? null : txtTelefon.Text.Trim();
                    _bayi.Fax = string.IsNullOrWhiteSpace(txtFax.Text) ? null : txtFax.Text.Trim();
                    _bayi.Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();
                    _bayi.Adres = string.IsNullOrWhiteSpace(txtAdres.Text) ? null : txtAdres.Text.Trim();

                    btnKaydet.IsEnabled = false;
                    var basarili = await _bayiRepository.BayiGuncelleAsync(_bayi);
                    btnKaydet.IsEnabled = true;

                    if (basarili)
                    {
                        MessageBox.Show("Bayi başarıyla güncellendi!", 
                            "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Bayi güncellenirken bir hata oluştu.", 
                            "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }

                DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                btnKaydet.IsEnabled = true;
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
