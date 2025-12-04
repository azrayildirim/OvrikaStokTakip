using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiYonetimWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private ObservableCollection<StokKartiTableItem> _tumStokListesi = new ObservableCollection<StokKartiTableItem>();
        private ObservableCollection<StokKartiTableItem> _filtreliListe = new ObservableCollection<StokKartiTableItem>();

        public StokKartiYonetimWindow()
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            
            // Pencere yüklendikten sonra verileri çek
            Loaded += StokKartiYonetimWindow_Loaded;
        }

        private async void StokKartiYonetimWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBayiListesi();
            LoadStokKartlari();
        }

        private async Task LoadBayiListesi()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiListesi = new List<Bayi>();
                
                // "Tümü" seçeneği için özel item
                bayiListesi.Add(new Bayi { BayiId = -1, BayiAdi = "Tümü (Ana Depo + Aktif Bayiler)" });
                bayiListesi.Add(new Bayi { BayiId = 0, BayiAdi = "📦 Sadece Ana Depo" });
                
                // Sadece aktif bayileri ekle
                foreach (var bayi in bayiler.Where(b => b.Aktif))
                {
                    bayiListesi.Add(new Bayi 
                    { 
                        BayiId = bayi.BayiId, 
                        BayiAdi = $"🏢 {bayi.BayiAdi}" 
                    });
                }
                
                cmbBayiFiltre.ItemsSource = bayiListesi;
                cmbBayiFiltre.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi listesi yüklenirken hata: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void LoadStokKartlari()
        {
            try
            {
                // Aktif bayileri al
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var aktifBayiIdler = bayiler.Where(b => b.Aktif).Select(b => b.BayiId).ToList();
                
                var tumStoklar = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                
                // Sadece aktif bayilere ait stok kartlarını filtrele (Ana Depo hariç - BayiId null veya 0)
                var filtrelenmisStoklar = tumStoklar.Where(s => 
                    s.BayiId == null || 
                    s.BayiId == 0 || 
                    aktifBayiIdler.Contains(s.BayiId.Value)
                ).ToList();
                
                var anaUrunler = filtrelenmisStoklar.Where(s => string.IsNullOrWhiteSpace(s.UstUrunStokKodu)).ToList();
                
                if (txtToplamStok != null)
                    txtToplamStok.Text = $"Toplam: {filtrelenmisStoklar.Count} stok kartı ({anaUrunler.Count} ana ürün)";

                _tumStokListesi.Clear();

                foreach (var anaUrun in anaUrunler)
                {
                    // Ana ürünü ekle
                    _tumStokListesi.Add(new StokKartiTableItem
                    {
                        StokKartiId = anaUrun.StokKartiId,
                        StokKodu = anaUrun.StokKodu,
                        StokAdi = anaUrun.StokAdi,
                        UrunKodu = anaUrun.UrunKodu ?? "-",
                        Barkod = anaUrun.Barkod ?? "-",
                        UrunAile = anaUrun.UrunAile ?? "",
                        Aciklama = anaUrun.Aciklama ?? "",
                        UstUrunStokKodu = "-",
                        GerekliAdet = 1,
                        Icon = "📦",
                        IsAnaUrun = true,
                        Level = 0,
                        BayiId = anaUrun.BayiId ?? 0
                    });

                    // Alt ürünleri ekle (filtrelenmiş listeden)
                    var altUrunler = filtrelenmisStoklar.Where(s => s.UstUrunStokKodu == anaUrun.StokKodu).ToList();
                    foreach (var altUrun in altUrunler)
                    {
                        _tumStokListesi.Add(new StokKartiTableItem
                        {
                            StokKartiId = altUrun.StokKartiId,
                            StokKodu = altUrun.StokKodu,
                            StokAdi = altUrun.StokAdi,
                            UrunKodu = altUrun.UrunKodu ?? "-",
                            Barkod = altUrun.Barkod ?? "-",
                            UrunAile = altUrun.UrunAile ?? "",
                            Aciklama = altUrun.Aciklama ?? "",
                            UstUrunStokKodu = altUrun.UstUrunStokKodu ?? "-",
                            GerekliAdet = altUrun.GerekliAdet,
                            Icon = "└─ 📄",
                            IsAnaUrun = false,
                            Level = 1,
                            BayiId = altUrun.BayiId ?? 0
                        });
                    }
                }

                UygulaFiltreler();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartları yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UygulaFiltreler()
        {
            if (dgStokKartlari == null) return; // Pencere henüz yüklenmemişse çık
            
            var aramaMetni = txtArama?.Text?.ToLower() ?? "";
            var seciliBayiId = (cmbBayiFiltre?.SelectedValue as int?) ?? -1;

            var filtrelenmis = _tumStokListesi.AsEnumerable();

            // Arama filtresi
            if (!string.IsNullOrWhiteSpace(aramaMetni))
            {
                filtrelenmis = filtrelenmis.Where(s =>
                    s.StokKodu.ToLower().Contains(aramaMetni) ||
                    s.StokAdi.ToLower().Contains(aramaMetni) ||
                    s.UrunKodu.ToLower().Contains(aramaMetni) ||
                    s.Barkod.ToLower().Contains(aramaMetni) ||
                    s.UrunAile.ToLower().Contains(aramaMetni) ||
                    s.Aciklama.ToLower().Contains(aramaMetni)
                );
            }

   
            // Bayi filtresi
            if (seciliBayiId != -1) // -1 = Tümü
            {
                filtrelenmis = filtrelenmis.Where(s => s.BayiId == seciliBayiId);
            }

            _filtreliListe = new ObservableCollection<StokKartiTableItem>(filtrelenmis);
            dgStokKartlari.ItemsSource = _filtreliListe;
        }

        private void CmbBayiFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0)
                UygulaFiltreler();
        }

        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0) // Veri yüklendiyse filtrele
                UygulaFiltreler();
        }

        private void CmbFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_tumStokListesi.Count > 0) // Veri yüklendiyse filtrele
                UygulaFiltreler();
        }

        private void BtnTemizle_Click(object sender, RoutedEventArgs e)
        {
            if (txtArama != null)
            {
                txtArama.Text = "";

            }
        }

        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            LoadStokKartlari();
            MessageBox.Show("Stok kartları başarıyla yenilendi!", "Bilgi",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void BtnDuzenle_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag == null) return;

            var stokKartiId = Convert.ToInt32(button.Tag);

            try
            {
                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId);
                if (stokKarti == null)
                {
                    MessageBox.Show("Stok kartı bulunamadı!", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var duzenleWindow = new StokKartiDuzenleWindow(stokKarti);
                duzenleWindow.Owner = this;
                
                if (duzenleWindow.ShowDialog() == true)
                {
                    LoadStokKartlari();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı düzenlenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag == null) return;

            var stokKartiId = Convert.ToInt32(button.Tag);

            try
            {
                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId);
                if (stokKarti == null)
                {
                    MessageBox.Show("Stok kartı bulunamadı!", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var silWindow = new StokKartiSilWindow(stokKarti);
                silWindow.Owner = this;
                
                if (silWindow.ShowDialog() == true && silWindow.Silindi)
                {
                    // Ana ürün ise alt ürün sayısını kontrol et
                    int altUrunSayisi = 0;
                    if (string.IsNullOrWhiteSpace(stokKarti.UstUrunStokKodu))
                    {
                        var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(stokKarti.StokKodu);
                        altUrunSayisi = altUrunler?.Count ?? 0;
                    }

                    var silindi = await _stokKartiRepository.StokKartiSilAsync(stokKartiId);
                    
                    if (silindi)
                    {
                        string mesaj = "Stok kartı başarıyla silindi!";
                        if (altUrunSayisi > 0)
                        {
                            mesaj += $"\n\n{altUrunSayisi} adet alt ürün de silindi.";
                        }
                        MessageBox.Show(mesaj, "Başarılı",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadStokKartlari();
                    }
                    else
                    {
                        MessageBox.Show("Stok kartı silinemedi!\n\nBu ürün başka kayıtlarda kullanılıyor olabilir.", "Hata",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı silinirken hata oluştu: {ex.Message}\n\nBu ürün başka kayıtlarda kullanılıyor olabilir.", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnManuelGiris_Click(object sender, RoutedEventArgs e)
        {
            var stokKartiWindow = new StokKartiWindow();
            stokKartiWindow.Owner = this;
            stokKartiWindow.ShowDialog();
            
            // Pencere kapandıktan sonra listeyi yenile
            LoadStokKartlari();
        }
        
        private void BtnExcelYukle_Click(object sender, RoutedEventArgs e)
        {
            var excelImportWindow = new ExcelImportWindow();
            excelImportWindow.Owner = this;
            
            if (excelImportWindow.ShowDialog() == true)
            {
                // Import başarılı - listeyi yenile
                LoadStokKartlari();
            }
        }

        private async void BtnGoruntule_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag == null) return;

            var stokKartiId = Convert.ToInt32(button.Tag);

            try
            {
                var stokKarti = await _stokKartiRepository.StokKartiIdIleGetirAsync(stokKartiId);
                if (stokKarti == null)
                {
                    MessageBox.Show("Stok kartı bulunamadı!", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var detayWindow = new StokKartiDetayWindow(stokKarti);
                detayWindow.Owner = this;
                detayWindow.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı görüntülenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnExcelAktar_Click(object sender, RoutedEventArgs e)
        {
            if (_filtreliListe == null || _filtreliListe.Count == 0)
            {
                MessageBox.Show("Aktarılacak stok kartı bulunamadı.", "Bilgi",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Stok kartlarını Excel'e aktar",
                Filter = "Excel (CSV) Dosyası (*.csv)|*.csv|Tüm Dosyalar (*.*)|*.*",
                FileName = $"stok_kartlari_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                using (var writer = new StreamWriter(dialog.FileName, false, new UTF8Encoding(true)))
                {
                    string Escape(string? value)
                    {
                        var v = value ?? string.Empty;
                        v = v.Replace("\"", "\"\"");
                        return $"\"{v}\"";
                    }

                    // Başlık satırı
                    writer.WriteLine(string.Join(";", new[]
                    {
                        "StokKodu","StokAdi","UrunKodu","Barkod","UrunAile",
                        "UstUrunStokKodu","GerekliAdet","BayiId"
                    }));

                    // Satırlar
                    foreach (var item in _filtreliListe)
                    {
                        var line = string.Join(";", new[]
                        {
                            Escape(item.StokKodu),
                            Escape(item.StokAdi),
                            Escape(item.UrunKodu),
                            Escape(item.Barkod),
                            Escape(item.UrunAile),
                            Escape(item.UstUrunStokKodu),
                            Escape(item.GerekliAdet.ToString()),
                            Escape(item.BayiId.ToString())
                        });

                        writer.WriteLine(line);
                    }
                }

                MessageBox.Show("Stok kartları başarıyla dışa aktarıldı.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Excel'e aktarım sırasında hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // DataGrid için düz liste elemanı
    public class StokKartiTableItem
    {
        public int StokKartiId { get; set; }
        public string StokKodu { get; set; } = "";
        public string StokAdi { get; set; } = "";
        public string UrunKodu { get; set; } = "";
        public string Barkod { get; set; } = "";
        public string UrunAile { get; set; } = "";
        public string Aciklama { get; set; } = "";
        public string UstUrunStokKodu { get; set; } = "";
        public int GerekliAdet { get; set; } = 1;
        public string Icon { get; set; } = "📦";
        public bool IsAnaUrun { get; set; } = true;
        public int Level { get; set; } = 0;
        public int BayiId { get; set; } = 0; // 0 = Ana Depo

        public string GerekliAdetText => GerekliAdet > 1 ? $"x{GerekliAdet}" : "-";
        
        // Girintili görünüm için margin
        public Thickness StokKoduMargin => new Thickness(Level * 20, 0, 0, 0);
        public Thickness StokAdiMargin => new Thickness(Level * 20, 0, 0, 0);
        
        // Renk ayarları
        public string StokKoduColor => IsAnaUrun ? "#673AB7" : "#9C27B0";
        public string StokAdiColor => IsAnaUrun ? "#424242" : "#757575";
        public FontWeight StokAdiFontWeight => IsAnaUrun ? FontWeights.Bold : FontWeights.Normal;
        
        // Satır arka plan rengi
        public Brush RowBackground => IsAnaUrun 
            ? new SolidColorBrush(Color.FromRgb(255, 255, 255)) 
            : new SolidColorBrush(Color.FromRgb(250, 250, 250));
    }
}

