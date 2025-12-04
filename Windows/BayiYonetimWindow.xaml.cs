using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiYonetimWindow : Window
    {
        private readonly IBayiRepository _bayiRepository;
        private List<Bayi> _tumBayiler = new List<Bayi>();

        public BayiYonetimWindow()
        {
            InitializeComponent();
            _bayiRepository = new BayiRepository();
            
            // Arama için TextChanged event
            txtArama.TextChanged += TxtArama_TextChanged;
            
            LoadBayiler();
        }

        private async void LoadBayiler()
        {
            try
            {
                _tumBayiler = (await _bayiRepository.TumBayileriGetirAsync()).ToList();
                dgBayiler.ItemsSource = _tumBayiler;
                UpdateStatistics();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayiler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private void UpdateStatistics()
        {
            // Toplam bayi sayısı
            txtToplamBayi.Text = _tumBayiler.Count.ToString();
            
            // Aktif bayiler
            var aktifBayiler = _tumBayiler.Count(b => b.Aktif);
            txtAktifBayi.Text = aktifBayiler.ToString();
            
            // Bu ay eklenen bayiler
            var buAyEklenen = _tumBayiler.Count(b => 
                b.OlusturmaTarihi.HasValue && 
                b.OlusturmaTarihi.Value.Year == DateTime.Now.Year &&
                b.OlusturmaTarihi.Value.Month == DateTime.Now.Month);
            txtBuAyEklenen.Text = buAyEklenen.ToString();
        }
        
        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            var aramaMetni = txtArama.Text.ToLower();
            
            if (string.IsNullOrWhiteSpace(aramaMetni))
            {
                dgBayiler.ItemsSource = _tumBayiler;
            }
            else
            {
                var filtrelenmis = _tumBayiler.Where(b =>
                    (b.BayiAdi?.ToLower().Contains(aramaMetni) ?? false) ||
                    (b.Telefon?.ToLower().Contains(aramaMetni) ?? false) ||
                    (b.Email?.ToLower().Contains(aramaMetni) ?? false) ||
                    (b.VergiNo?.ToLower().Contains(aramaMetni) ?? false) ||
                    (b.Adres?.ToLower().Contains(aramaMetni) ?? false)
                ).ToList();
                
                dgBayiler.ItemsSource = filtrelenmis;
            }
        }
        
        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            txtArama.Text = "";
            LoadBayiler();
        }

        private void BtnYeniBayi_Click(object sender, RoutedEventArgs e)
        {
            var bayiFormWindow = new BayiFormWindow();
            bayiFormWindow.Owner = this;
            if (bayiFormWindow.ShowDialog() == true)
            {
                LoadBayiler();
            }
        }

        private async void BtnDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int bayiId)
            {
                try
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(bayiId);
                    if (bayi != null)
                    {
                        var bayiFormWindow = new BayiFormWindow(bayi);
                        bayiFormWindow.Owner = this;
                        if (bayiFormWindow.ShowDialog() == true)
                        {
                            LoadBayiler();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnDurumDegistir_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int bayiId)
            {
                try
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(bayiId);
                    if (bayi != null)
                    {
                        var durumWindow = new BayiPasifWindow(bayi);
                        durumWindow.Owner = this;
                        
                        if (durumWindow.ShowDialog() == true)
                        {
                            // İşlem pencerede yapıldı, sadece listeyi yenile
                            LoadBayiler();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnGoruntule_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int bayiId)
            {
                try
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(bayiId);
                    if (bayi != null)
                    {
                        var detayWindow = new BayiDetayWindow(bayi);
                        detayWindow.Owner = this;
                        detayWindow.ShowDialog();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void dgBayiler_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Seçim değiştiğinde yapılacak işlemler
        }
    }
}

