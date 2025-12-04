using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class KullaniciYonetimWindow : Window
    {
        private readonly IKullaniciRepository _kullaniciRepository;
        private List<Kullanici> _tumKullanicilar = new List<Kullanici>();

        public KullaniciYonetimWindow()
        {
            InitializeComponent();
            _kullaniciRepository = new KullaniciRepository();
            
            // Arama için TextChanged event
            txtArama.TextChanged += TxtArama_TextChanged;
            
            LoadKullanicilar();
        }

        private async void LoadKullanicilar()
        {
            try
            {
                _tumKullanicilar = (await _kullaniciRepository.TumKullanicilariGetirAsync()).ToList();
                dgKullanicilar.ItemsSource = _tumKullanicilar;
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Kullanıcılar yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void UpdateStatistics()
        {
            // Toplam kullanıcı sayısı
            txtToplamKullanici.Text = _tumKullanicilar.Count.ToString();
            
            // Admin kullanıcılar (RolId = 1)
            var adminSayisi = _tumKullanicilar.Count(k => k.RolId == 1);
            txtAdminKullanici.Text = adminSayisi.ToString();
            
            // Bayi kullanıcılar (RolId = 3)
            var bayiSayisi = _tumKullanicilar.Count(k => k.RolId == 3);
            txtBayiKullanici.Text = bayiSayisi.ToString();
        }
        
        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            var aramaMetni = txtArama.Text.ToLower();
            
            if (string.IsNullOrWhiteSpace(aramaMetni))
            {
                dgKullanicilar.ItemsSource = _tumKullanicilar;
            }
            else
            {
                var filtrelenmis = _tumKullanicilar.Where(k =>
                    (k.AdSoyad?.ToLower().Contains(aramaMetni) ?? false) ||
                    (k.KullaniciAdi?.ToLower().Contains(aramaMetni) ?? false) ||
                    (k.BayiAdi?.ToLower().Contains(aramaMetni) ?? false) ||
                    (k.Telefon?.ToLower().Contains(aramaMetni) ?? false) ||
                    (k.Eposta?.ToLower().Contains(aramaMetni) ?? false) ||
                    k.KullaniciId.ToString().Contains(aramaMetni)
                ).ToList();
                
                dgKullanicilar.ItemsSource = filtrelenmis;
            }
        }
        
        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            txtArama.Text = "";
            LoadKullanicilar();
        }

        private void BtnYeniKullanici_Click(object sender, RoutedEventArgs e)
        {
            var kullaniciFormWindow = new KullaniciFormWindow();
            kullaniciFormWindow.Owner = this;
            if (kullaniciFormWindow.ShowDialog() == true)
            {
                LoadKullanicilar();
            }
        }

        private void BtnGoruntule_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int kullaniciId)
            {
                var kullanici = _tumKullanicilar.FirstOrDefault(k => k.KullaniciId == kullaniciId);
                if (kullanici != null)
                {
                    var detayWindow = new KullaniciDetayWindow(kullanici);
                    detayWindow.Owner = this;
                    detayWindow.ShowDialog();
                }
            }
        }

        private async void BtnDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int kullaniciId)
            {
                try
                {
                    var kullanici = await _kullaniciRepository.KullaniciIdIleGetirAsync(kullaniciId);
                    if (kullanici != null)
                    {
                        var kullaniciFormWindow = new KullaniciFormWindow(kullanici);
                        kullaniciFormWindow.Owner = this;
                        if (kullaniciFormWindow.ShowDialog() == true)
                        {
                            LoadKullanicilar();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int kullaniciId)
            {
                var result = MessageBox.Show(
                    "Bu kullanıcıyı silmek istediğinize emin misiniz?\nBu işlem geri alınamaz!",
                    "Kullanıcı Sil", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var basarili = await _kullaniciRepository.KullaniciSilAsync(kullaniciId);
                        if (basarili)
                        {
                            MessageBox.Show("Kullanıcı başarıyla silindi.", "Başarılı", 
                                MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadKullanicilar();
                        }
                        else
                        {
                            MessageBox.Show("Kullanıcı silinirken bir hata oluştu.", "Hata", 
                                MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Hata: {ex.Message}", "Hata", 
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}

