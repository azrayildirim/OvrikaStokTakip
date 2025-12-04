using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiCikisFaturaDetayWindow : Window
    {
        private readonly ICikisFaturaRepository _faturaRepository;
        private readonly IBayiRepository _bayiRepository;
        private readonly int _faturaId;
        private readonly int _bayiId;
        private CikisFatura? _fatura;

        public BayiCikisFaturaDetayWindow(int faturaId, int bayiId)
        {
            InitializeComponent();
            _faturaRepository = new CikisFaturaRepository();
            _bayiRepository = new BayiRepository();
            _faturaId = faturaId;
            _bayiId = bayiId;

            Loaded += BayiCikisFaturaDetayWindow_Loaded;
        }

        private async void BayiCikisFaturaDetayWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadFaturaData();
        }

        private async System.Threading.Tasks.Task LoadFaturaData()
        {
            try
            {
                _fatura = await _faturaRepository.FaturaIdIleGetirAsync(_faturaId);
                if (_fatura == null)
                {
                    MessageBox.Show("Fatura bulunamadı.", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    this.Close();
                    return;
                }

                // Güvenlik kontrolü: Bayi sadece kendi faturasını görebilir
                if (_fatura.BayiId != _bayiId)
                {
                    MessageBox.Show("Bu faturaya erişim yetkiniz bulunmamaktadır.", "Yetki Hatası",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    this.Close();
                    return;
                }

                // Bayi bilgisini yükle
                if (_fatura.BayiId > 0)
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(_fatura.BayiId);
                    _fatura.Bayi = bayi;
                }

                // Detayları yükle
                var detaylar = await _faturaRepository.FaturaDetaylariniGetirAsync(_faturaId);
                _fatura.Detaylar = detaylar;

                // UI'ı doldur
                txtBaslik.Text = $"📤 Çıkış İrsaliye Detayları - {_fatura.FaturaNo}";
                txtFaturaNo.Text = _fatura.FaturaNo;
                txtFaturaTarihi.Text = _fatura.FaturaTarihi.ToString("dd.MM.yyyy");
                txtBayiAdi.Text = _fatura.Bayi?.BayiAdi ?? "Bilinmeyen Bayi";
                txtIrsaliyeNo.Text = _fatura.IrsaliyeNo ?? "-";

                // Toplam tutarı hesapla
                decimal toplamTutar = detaylar.Sum(d => d.Tutar);
                txtToplamTutar.Text = $"{toplamTutar:N2} ₺";

                // Ana ürünleri ve alt ürünlerini grupla ve sırala
                var anaUrunler = detaylar.Where(d => d.StokKarti?.AnaUrunMu == true)
                    .OrderBy(d => d.StokKarti?.StokAdi ?? "")
                    .ToList();
                
                var altUrunler = detaylar.Where(d => d.StokKarti?.AnaUrunMu == false)
                    .OrderBy(d => d.StokKarti?.UstUrunStokKodu ?? "")
                    .ThenBy(d => d.StokKarti?.StokAdi ?? "")
                    .ToList();

                var siralanmisDetaylar = new List<CikisFaturaDetay>();
                
                foreach (var anaUrun in anaUrunler)
                {
                    siralanmisDetaylar.Add(anaUrun);
                    
                    // Bu ana ürünün alt ürünlerini ekle
                    var buAnaUrununAltUrunleri = altUrunler
                        .Where(a => a.StokKarti?.UstUrunStokKodu == anaUrun.StokKarti?.StokKodu)
                        .ToList();
                    
                    foreach (var altUrun in buAnaUrununAltUrunleri)
                    {
                        siralanmisDetaylar.Add(altUrun);
                    }
                }
                
                // Alt ürünü olmayan stokları da ekle (eğer varsa)
                var eklenmeyenAltUrunler = altUrunler
                    .Where(a => !siralanmisDetaylar.Contains(a))
                    .ToList();
                
                foreach (var stok in eklenmeyenAltUrunler)
                {
                    siralanmisDetaylar.Add(stok);
                }

                // DataGrid'i doldur
                dgDetaylar.ItemsSource = new ObservableCollection<CikisFaturaDetay>(siralanmisDetaylar);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Fatura detayları yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnPdfAktar_Click(object sender, RoutedEventArgs e)
        {
            if (_fatura == null || _fatura.Detaylar == null)
            {
                MessageBox.Show("Fatura bilgileri yüklenemedi.", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Güvenlik kontrolü: Bayi sadece kendi faturasını PDF olarak oluşturabilir
            if (_fatura.BayiId != _bayiId)
            {
                MessageBox.Show("Bu faturaya erişim yetkiniz bulunmamaktadır.", "Yetki Hatası",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var pdfService = new PdfFaturaService();
                var result = await pdfService.CikisIrsaliyesiPdfOlusturAsync(_fatura, _fatura.Detaylar);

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

        private void BtnKapat_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}



