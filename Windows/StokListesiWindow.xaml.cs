using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokListesiWindow : Window
    {
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly IBayiRepository _bayiRepository;
        private readonly IStokKartiRepository _stokKartiRepository;
        private ObservableCollection<BayiStok> _tumStoklar;
        private ObservableCollection<BayiStok> _filtreliStoklar;

        public StokListesiWindow()
        {
            InitializeComponent();
            _bayiStokRepository = new BayiStokRepository();
            _bayiRepository = new BayiRepository();
            _stokKartiRepository = new StokKartiRepository();
            _tumStoklar = new ObservableCollection<BayiStok>();
            _filtreliStoklar = new ObservableCollection<BayiStok>();
            
            dgStokListesi.ItemsSource = _filtreliStoklar;
            
            Loaded += StokListesiWindow_Loaded;
        }

        private async void StokListesiWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadBayiListesi();
            await LoadStokListesi();
        }

        private async Task LoadBayiListesi()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiListesi = new System.Collections.Generic.List<Bayi>();
                
                // "Tümü" seçeneği
                bayiListesi.Add(new Bayi { BayiId = -1, BayiAdi = "Tümü" });
                
                // Aktif bayileri ekle
                foreach (var bayi in bayiler.Where(b => b.Aktif))
                {
                    bayiListesi.Add(bayi);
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

        private async Task LoadStokListesi()
        {
            try
            {
                var stoklar = await _bayiStokRepository.TumBayiStoklariniGetirAsync();
                
                // StokKarti bilgilerini tam olarak yükle
                var tumStokKartlari = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                var stokKartiDict = tumStokKartlari.ToDictionary(sk => sk.StokKartiId);
                
                // Her BayiStok için StokKarti'yi tam olarak yükle
                foreach (var stok in stoklar)
                {
                    if (stokKartiDict.TryGetValue(stok.StokKartiId, out var tamStokKarti))
                    {
                        stok.StokKarti = tamStokKarti;
                    }
                }
                
                _tumStoklar.Clear();
                _filtreliStoklar.Clear();

                // Ana ürünleri ve alt ürünlerini grupla
                var anaUrunler = stoklar.Where(s => s.StokKarti?.AnaUrunMu == true)
                    .OrderBy(s => s.BayiAdi ?? "")
                    .ThenBy(s => s.StokKarti?.StokAdi ?? "")
                    .ToList();
                
                var altUrunler = stoklar.Where(s => s.StokKarti?.AnaUrunMu == false)
                    .OrderBy(s => s.BayiAdi ?? "")
                    .ThenBy(s => s.StokKarti?.UstUrunStokKodu ?? "")
                    .ThenBy(s => s.StokKarti?.StokAdi ?? "")
                    .ToList();

                // Bayi bazında grupla ve ana ürünleri ekle
                var bayiGruplari = anaUrunler.GroupBy(s => s.BayiId).ToList();
                
                foreach (var bayiGrubu in bayiGruplari)
                {
                    var bayiAnaUrunleri = bayiGrubu.ToList();
                    
                    foreach (var stok in bayiAnaUrunleri)
                    {
                        _tumStoklar.Add(stok);
                        
                        // Bu ana ürünün alt ürünlerini ekle (aynı bayi için)
                        var buAnaUrununAltUrunleri = altUrunler
                            .Where(a => a.BayiId == stok.BayiId && 
                                       a.StokKarti?.UstUrunStokKodu == stok.StokKarti?.StokKodu)
                            .ToList();
                        
                        foreach (var altUrun in buAnaUrununAltUrunleri)
                        {
                            _tumStoklar.Add(altUrun);
                        }
                    }
                }
                
                // Alt ürünü olmayan stokları da ekle (eğer varsa)
                var eklenmeyenAltUrunler = altUrunler
                    .Where(a => !_tumStoklar.Contains(a))
                    .ToList();
                
                foreach (var stok in eklenmeyenAltUrunler)
                {
                    _tumStoklar.Add(stok);
                }

                UygulaFiltreler();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok listesi yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UygulaFiltreler()
        {
            _filtreliStoklar.Clear();

            // Bayi filtresi
            int? seciliBayiId = null;
            if (cmbBayiFiltre.SelectedValue is int bayiId && bayiId > 0)
            {
                seciliBayiId = bayiId;
            }

            // Arama filtresi
            var aramaMetni = txtArama.Text?.ToLower() ?? "";

            var filtrelenmis = _tumStoklar.Where(s =>
                (seciliBayiId == null || s.BayiId == seciliBayiId) &&
                (string.IsNullOrWhiteSpace(aramaMetni) ||
                 (s.StokKarti?.StokKodu?.ToLower().Contains(aramaMetni) ?? false) ||
                 (s.StokKarti?.StokAdi?.ToLower().Contains(aramaMetni) ?? false) ||
                 (s.StokKarti?.Barkod?.ToLower().Contains(aramaMetni) ?? false))
            ).ToList();

            foreach (var stok in filtrelenmis)
            {
                _filtreliStoklar.Add(stok);
            }

            UpdateStatistics();
        }

        private void UpdateStatistics()
        {
            var toplamStok = _filtreliStoklar.Count;
            var toplamMiktar = _filtreliStoklar.Sum(s => s.Miktar);
            var toplamBayi = _filtreliStoklar.Select(s => s.BayiId).Distinct().Count();

            txtToplamStok.Text = toplamStok.ToString();
            txtToplamMiktar.Text = toplamMiktar.ToString("N0");
            txtToplamBayi.Text = toplamBayi.ToString();
        }

        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            UygulaFiltreler();
        }

        private void CmbBayiFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UygulaFiltreler();
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            await LoadStokListesi();
            txtArama.Text = "";
            cmbBayiFiltre.SelectedIndex = 0;
        }

        private void BtnExcelAktar_Click(object sender, RoutedEventArgs e)
        {
            if (_filtreliStoklar == null || _filtreliStoklar.Count == 0)
            {
                MessageBox.Show("Aktarılacak stok kaydı bulunamadı.", "Bilgi",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "Stok listesini Excel'e aktar",
                Filter = "Excel (CSV) Dosyası (*.csv)|*.csv|Tüm Dosyalar (*.*)|*.*",
                FileName = $"stok_listesi_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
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
                        "Bayi Adı", "Stok Kodu", "Stok Adı", "Barkod", "Miktar", "Son Güncelleme"
                    }));

                    // Satırlar
                    foreach (var stok in _filtreliStoklar)
                    {
                        var line = string.Join(";", new[]
                        {
                            Escape(stok.BayiAdi),
                            Escape(stok.StokKarti?.StokKodu),
                            Escape(stok.StokKarti?.StokAdi),
                            Escape(stok.StokKarti?.Barkod),
                            Escape(stok.Miktar.ToString()),
                            Escape(stok.SonGuncellemeTarihi?.ToString("dd.MM.yyyy HH:mm"))
                        });

                        writer.WriteLine(line);
                    }
                }

                MessageBox.Show("Stok listesi başarıyla Excel'e aktarıldı.", "Başarılı",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Excel'e aktarım sırasında hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

