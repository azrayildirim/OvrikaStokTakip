using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using BCrypt.Net;

namespace OvrikaStokTakip.Windows
{
    public partial class KullaniciFormWindow : Window
    {
        private readonly IKullaniciRepository _kullaniciRepository;
        private readonly IBayiRepository _bayiRepository;
        private readonly Kullanici? _kullanici;

        public KullaniciFormWindow()
        {
            InitializeComponent();
            _kullaniciRepository = new KullaniciRepository();
            _bayiRepository = new BayiRepository();
            LoadBayiler();
        }

        public KullaniciFormWindow(Kullanici kullanici) : this()
        {
            _kullanici = kullanici;
            txtBaslik.Text = "✏️ Kullanıcı Düzenle";
            txtKullaniciAdi.Text = kullanici.KullaniciAdi;
            txtKullaniciAdi.IsEnabled = false; // Kullanıcı adı değiştirilemez
            txtAdSoyad.Text = kullanici.AdSoyad ?? string.Empty;
            txtTelefon.Text = kullanici.Telefon ?? string.Empty;
            txtEposta.Text = kullanici.Eposta ?? string.Empty;
            cmbBayi.SelectedValue = kullanici.BayiId;
            
            // Rol seçimi
            foreach (ComboBoxItem item in cmbRol.Items)
            {
                if (item.Tag?.ToString() == kullanici.RolId?.ToString())
                {
                    cmbRol.SelectedItem = item;
                    break;
                }
            }
        }

        private async void LoadBayiler()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                // Sadece aktif bayileri göster
                var aktifBayiler = bayiler.Where(b => b.Aktif).ToList();
                aktifBayiler.Insert(0, new Bayi { BayiId = 0, BayiAdi = "Bayi Seçiniz" });
                cmbBayi.ItemsSource = aktifBayiler;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayiler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbBayi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Bayi seçildiğinde rolü otomatik olarak "Bayi" yap
            if (cmbBayi.SelectedValue != null && cmbBayi.SelectedValue is int bayiId && bayiId > 0)
            {
                foreach (ComboBoxItem item in cmbRol.Items)
                {
                    if (item.Tag?.ToString() == "3") // Bayi rolü
                    {
                        cmbRol.SelectedItem = item;
                        break;
                    }
                }
            }
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAdSoyad.Text))
            {
                MessageBox.Show("Ad Soyad boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtAdSoyad.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtKullaniciAdi.Text))
            {
                MessageBox.Show("Kullanıcı adı boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtKullaniciAdi.Focus();
                return;
            }

            if (cmbRol.SelectedItem == null)
            {
                MessageBox.Show("Rol seçiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbRol.Focus();
                return;
            }

            var selectedRol = (cmbRol.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            if (string.IsNullOrEmpty(selectedRol) || !int.TryParse(selectedRol, out var rolId))
            {
                MessageBox.Show("Geçerli bir rol seçiniz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string sifreHash;
                if (_kullanici == null)
                {
                    // Yeni kullanıcı - şifre zorunlu
                    if (string.IsNullOrWhiteSpace(txtSifre.Password))
                    {
                        MessageBox.Show("Şifre boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtSifre.Focus();
                        return;
                    }
                    // BCrypt hash oluştur
                    sifreHash = BCrypt.Net.BCrypt.HashPassword(txtSifre.Password);
                }
                else
                {
                    // Güncelleme - şifre değiştirilmediyse eski hash'i kullan
                    if (string.IsNullOrWhiteSpace(txtSifre.Password))
                    {
                        sifreHash = _kullanici.SifreHash;
                    }
                    else
                    {
                        // BCrypt hash oluştur
                        sifreHash = BCrypt.Net.BCrypt.HashPassword(txtSifre.Password);
                    }
                }

                int? bayiId = null;
                if (cmbBayi.SelectedValue != null && cmbBayi.SelectedValue is int selectedBayiId && selectedBayiId > 0)
                {
                    bayiId = selectedBayiId;
                }

                if (_kullanici == null)
                {
                    // Yeni kullanıcı ekle
                    var yeniKullanici = new Kullanici
                    {
                        KullaniciAdi = txtKullaniciAdi.Text.Trim(),
                        SifreHash = sifreHash,
                        BayiId = bayiId,
                        RolId = rolId,
                        AdSoyad = txtAdSoyad.Text.Trim(),
                        Telefon = string.IsNullOrWhiteSpace(txtTelefon.Text) ? null : txtTelefon.Text.Trim(),
                        Eposta = string.IsNullOrWhiteSpace(txtEposta.Text) ? null : txtEposta.Text.Trim()
                    };

                    btnKaydet.IsEnabled = false;
                    var kullaniciId = await _kullaniciRepository.KullaniciEkleAsync(yeniKullanici);
                    btnKaydet.IsEnabled = true;

                    MessageBox.Show($"Kullanıcı başarıyla eklendi!\nKullanıcı ID: {kullaniciId}", 
                        "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    // Kullanıcı güncelle
                    _kullanici.SifreHash = sifreHash;
                    _kullanici.BayiId = bayiId;
                    _kullanici.RolId = rolId;
                    _kullanici.AdSoyad = txtAdSoyad.Text.Trim();
                    _kullanici.Telefon = string.IsNullOrWhiteSpace(txtTelefon.Text) ? null : txtTelefon.Text.Trim();
                    _kullanici.Eposta = string.IsNullOrWhiteSpace(txtEposta.Text) ? null : txtEposta.Text.Trim();

                    btnKaydet.IsEnabled = false;
                    var basarili = await _kullaniciRepository.KullaniciGuncelleAsync(_kullanici);
                    btnKaydet.IsEnabled = true;

                    if (basarili)
                    {
                        MessageBox.Show("Kullanıcı başarıyla güncellendi!", 
                            "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Kullanıcı güncellenirken bir hata oluştu.", 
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
