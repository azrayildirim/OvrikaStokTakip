using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiStokWindow : Window
    {
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly int _bayiId;
        private readonly string _bayiAdi;

        private readonly ObservableCollection<BayiStok> _tumStoklar;
        private readonly ObservableCollection<BayiStok> _filtreliStoklar;

        public BayiStokWindow(int bayiId, string bayiAdi)
        {
            InitializeComponent();
            _bayiStokRepository = new BayiStokRepository();
            _bayiId = bayiId;
            _bayiAdi = bayiAdi;

            _tumStoklar = new ObservableCollection<BayiStok>();
            _filtreliStoklar = new ObservableCollection<BayiStok>();
            dgBayiStoklar.ItemsSource = _filtreliStoklar;

            txtBayiAdi.Text = $"{_bayiAdi} stokları";

            Loaded += async (_, __) => { await LoadBayiStoklari(_bayiId); };
        }

        private async Task LoadBayiStoklari(int bayiId)
        {
            try
            {
                var stoklar = await _bayiStokRepository.BayiStoklariniGetirAsync(bayiId);
                _tumStoklar.Clear();
                _filtreliStoklar.Clear();

                // Ana ürünleri ve alt ürünlerini grupla ve sırala
                var anaUrunler = stoklar.Where(s => s.StokKarti?.AnaUrunMu == true)
                    .OrderBy(s => s.StokKarti?.StokAdi ?? "")
                    .ToList();
                
                var altUrunler = stoklar.Where(s => s.StokKarti?.AnaUrunMu == false)
                    .OrderBy(s => s.StokKarti?.UstUrunStokKodu ?? "")
                    .ThenBy(s => s.StokKarti?.StokAdi ?? "")
                    .ToList();

                var siralanmisStoklar = new List<BayiStok>();
                
                foreach (var anaUrun in anaUrunler)
                {
                    siralanmisStoklar.Add(anaUrun);
                    
                    // Bu ana ürünün alt ürünlerini ekle
                    var buAnaUrununAltUrunleri = altUrunler
                        .Where(a => a.StokKarti?.UstUrunStokKodu == anaUrun.StokKarti?.StokKodu)
                        .ToList();
                    
                    foreach (var altUrun in buAnaUrununAltUrunleri)
                    {
                        siralanmisStoklar.Add(altUrun);
                    }
                }
                
                // Alt ürünü olmayan stokları da ekle (eğer varsa)
                var eklenmeyenAltUrunler = altUrunler
                    .Where(a => !siralanmisStoklar.Contains(a))
                    .ToList();
                
                foreach (var stok in eklenmeyenAltUrunler)
                {
                    siralanmisStoklar.Add(stok);
                }

                foreach (var stok in siralanmisStoklar)
                {
                    _tumStoklar.Add(stok);
                    _filtreliStoklar.Add(stok);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi stokları yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            await LoadBayiStoklari(_bayiId);
            txtArama.Text = string.Empty;
        }

        private void TxtArama_TextChanged(object sender, TextChangedEventArgs e)
        {
            var arama = txtArama.Text?.ToLower() ?? string.Empty;

            _filtreliStoklar.Clear();

            if (string.IsNullOrWhiteSpace(arama))
            {
                foreach (var stok in _tumStoklar)
                    _filtreliStoklar.Add(stok);
            }
            else
            {
                foreach (var stok in _tumStoklar)
                {
                    var stokKodu = stok.StokKarti?.StokKodu?.ToLower() ?? string.Empty;
                    var stokAdi = stok.StokKarti?.StokAdi?.ToLower() ?? string.Empty;
                    var barkod = stok.StokKarti?.Barkod?.ToLower() ?? string.Empty;

                    if (stokKodu.Contains(arama) || stokAdi.Contains(arama) || barkod.Contains(arama))
                    {
                        _filtreliStoklar.Add(stok);
                    }
                }
            }
        }
    }
}

