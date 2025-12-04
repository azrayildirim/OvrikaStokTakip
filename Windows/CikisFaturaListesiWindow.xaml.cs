using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class CikisFaturaListesiWindow : Window
    {
        private readonly ICikisFaturaRepository _faturaRepository;
        private ObservableCollection<CikisFatura> _tumFaturalar;
        private ObservableCollection<CikisFatura> _filtreliFaturalar;

        public CikisFaturaListesiWindow()
        {
            InitializeComponent();
            _faturaRepository = new CikisFaturaRepository();
            _tumFaturalar = new ObservableCollection<CikisFatura>();
            _filtreliFaturalar = new ObservableCollection<CikisFatura>();
            dgFaturalar.ItemsSource = _filtreliFaturalar;

            Loaded += CikisFaturaListesiWindow_Loaded;
        }

        private async void CikisFaturaListesiWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadFaturalar();
        }

        private async System.Threading.Tasks.Task LoadFaturalar()
        {
            try
            {
                var faturalar = await _faturaRepository.TumFaturalariGetirAsync();
                _tumFaturalar.Clear();
                _filtreliFaturalar.Clear();

                foreach (var fatura in faturalar)
                {
                    _tumFaturalar.Add(fatura);
                    _filtreliFaturalar.Add(fatura);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Faturalar yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            var aramaMetni = txtArama.Text?.ToLower() ?? "";

            _filtreliFaturalar.Clear();

            if (string.IsNullOrWhiteSpace(aramaMetni))
            {
                foreach (var fatura in _tumFaturalar)
                {
                    _filtreliFaturalar.Add(fatura);
                }
            }
            else
            {
                var filtrelenmis = _tumFaturalar.Where(f =>
                    (f.FaturaNo?.ToLower().Contains(aramaMetni) ?? false) ||
                    (f.Bayi?.BayiAdi?.ToLower().Contains(aramaMetni) ?? false) ||
                    (f.IrsaliyeNo?.ToLower().Contains(aramaMetni) ?? false)
                ).ToList();

                foreach (var fatura in filtrelenmis)
                {
                    _filtreliFaturalar.Add(fatura);
                }
            }
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            await LoadFaturalar();
            txtArama.Text = "";
        }

        private void DgFaturalar_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (dgFaturalar.SelectedItem is CikisFatura fatura)
            {
                BtnGoruntule_Click(sender, new RoutedEventArgs());
            }
        }

        private async void BtnGoruntule_Click(object sender, RoutedEventArgs e)
        {
            int faturaId;
            
            if (sender is Button button && button.Tag is int id)
            {
                faturaId = id;
            }
            else if (dgFaturalar.SelectedItem is CikisFatura fatura)
            {
                faturaId = fatura.FaturaId;
            }
            else
            {
                MessageBox.Show("Lütfen bir fatura seçiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var faturaDetayWindow = new CikisFaturaDetayWindow(faturaId);
                faturaDetayWindow.Owner = this;
                faturaDetayWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fatura detayları açılırken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnPdfAktar_Click(object sender, RoutedEventArgs e)
        {
            int faturaId;
            
            if (sender is Button button && button.Tag is int id)
            {
                faturaId = id;
            }
            else if (dgFaturalar.SelectedItem is CikisFatura fatura)
            {
                faturaId = fatura.FaturaId;
            }
            else
            {
                MessageBox.Show("Lütfen bir fatura seçiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var fatura = await _faturaRepository.FaturaIdIleGetirAsync(faturaId);
                if (fatura == null)
                {
                    MessageBox.Show("Fatura bulunamadı.", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var detaylar = await _faturaRepository.FaturaDetaylariniGetirAsync(faturaId);
                fatura.Detaylar = detaylar;

                var pdfService = new BLL.PdfFaturaService();
                var result = await pdfService.CikisIrsaliyesiPdfOlusturAsync(fatura, detaylar);

                if (result.Basarili)
                {
                    MessageBox.Show($"PDF başarıyla oluşturuldu!\n\n{result.Mesaj}", "Başarılı",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    
                    // PDF dosyasının bulunduğu klasörü aç ve dosyayı seçili göster
                    if (!string.IsNullOrEmpty(result.DosyaYolu) && File.Exists(result.DosyaYolu))
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "explorer.exe",
                                Arguments = $"/select,\"{result.DosyaYolu}\"",
                                UseShellExecute = true
                            });
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Klasör açılırken hata oluştu: {ex.Message}", "Uyarı",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
                else
                {
                    MessageBox.Show($"PDF oluşturulurken hata oluştu:\n\n{result.Mesaj}", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"PDF oluşturulurken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

