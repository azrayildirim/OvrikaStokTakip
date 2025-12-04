using System;
using System.Windows;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using BCrypt.Net;

namespace OvrikaStokTakip.Windows
{
    public partial class SifreDegistirWindow : Window
    {
        private readonly Kullanici _kullanici;
        private readonly IKullaniciRepository _kullaniciRepository;

        public SifreDegistirWindow(Kullanici kullanici)
        {
            InitializeComponent();
            _kullanici = kullanici;
            _kullaniciRepository = new KullaniciRepository();
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            // Validasyon
            if (string.IsNullOrWhiteSpace(txtMevcutSifre.Password))
            {
                MessageBox.Show("Mevcut şifre boş olamaz!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtMevcutSifre.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtYeniSifre.Password))
            {
                MessageBox.Show("Yeni şifre boş olamaz!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtYeniSifre.Focus();
                return;
            }

            if (txtYeniSifre.Password.Length < 6)
            {
                MessageBox.Show("Yeni şifre en az 6 karakter olmalıdır!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtYeniSifre.Focus();
                return;
            }

            if (txtYeniSifre.Password != txtYeniSifreTekrar.Password)
            {
                MessageBox.Show("Yeni şifreler eşleşmiyor!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                txtYeniSifreTekrar.Focus();
                return;
            }

            // Mevcut şifre kontrolü
            if (!BCrypt.Net.BCrypt.Verify(txtMevcutSifre.Password, _kullanici.SifreHash))
            {
                MessageBox.Show("Mevcut şifre yanlış!", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
                txtMevcutSifre.Focus();
                return;
            }

            try
            {
                // Şifreyi güncelle
                _kullanici.SifreHash = BCrypt.Net.BCrypt.HashPassword(txtYeniSifre.Password);
                var basarili = await _kullaniciRepository.KullaniciGuncelleAsync(_kullanici);

                if (basarili)
                {
                    MessageBox.Show("Şifre başarıyla değiştirildi!", "Başarılı", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Şifre değiştirilirken bir hata oluştu.", "Hata", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            this.Close();
        }
    }
}

