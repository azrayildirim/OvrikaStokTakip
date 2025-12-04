using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StoktanCikisWindow : Window
    {
        private readonly Kullanici _currentUser;
        private readonly int? _bayiId;
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly ICikisIrsaliyeService _cikisIrsaliyeService;
        private readonly ICikisIrsaliyeRepository _cikisIrsaliyeRepository;

        private ObservableCollection<StokKarti> _tumUrunler;
        private ObservableCollection<StokCikisItem> _secilenUrunler;

        public class StokCikisItem
        {
            public int StokKartiId { get; set; }
            public string StokKodu { get; set; } = string.Empty;
            public string StokAdi { get; set; } = string.Empty;
            public int Miktar { get; set; }
            public int MevcutStok { get; set; }
            public bool StokYetersiz => Miktar > MevcutStok;
            public bool AnaUrunMu { get; set; }
            public string? UstUrunStokKodu { get; set; }
        }

        public StoktanCikisWindow(Kullanici currentUser, int? bayiId = null)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _bayiId = bayiId;

            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            _bayiStokRepository = new BayiStokRepository();
            _cikisIrsaliyeRepository = new CikisIrsaliyeRepository();

            _cikisIrsaliyeService = new CikisIrsaliyeService(_cikisIrsaliyeRepository, _bayiStokRepository, _stokKartiRepository);

            _tumUrunler = new ObservableCollection<StokKarti>();
            _secilenUrunler = new ObservableCollection<StokCikisItem>();

            cmbUrun.ItemsSource = _tumUrunler;
            dgUrunler.ItemsSource = _secilenUrunler;
            dgUrunler.CellEditEnding += DgUrunler_CellEditEnding;

            Loaded += StoktanCikisWindow_Loaded;
        }

        private async void StoktanCikisWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUrunler();
            await LoadBayiBilgisi();
        }

        private async System.Threading.Tasks.Task LoadUrunler()
        {
            try
            {
                var tumUrunler = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                _tumUrunler.Clear();
                
                // Sadece seçili depoya ait ürünleri göster
                int hedefBayiId = _bayiId ?? 0;
                var filtrelenmisUrunler = tumUrunler.Where(u => 
                    u.BayiId == null || u.BayiId == 0 || u.BayiId == hedefBayiId
                ).ToList();
                
                // Sadece stokta olan ürünleri ekle
                foreach (var urun in filtrelenmisUrunler)
                {
                    var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, urun.StokKartiId);
                    var mevcutMiktar = bayiStok?.Miktar ?? 0;
                    
                    // Sadece stokta olan ürünleri ekle (miktar > 0)
                    if (mevcutMiktar > 0)
                    {
                        _tumUrunler.Add(urun);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ürünler yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async System.Threading.Tasks.Task LoadBayiBilgisi()
        {
            try
            {
                if (_bayiId.HasValue && _bayiId.Value > 0)
                {
                    var bayi = await _bayiRepository.BayiIdIleGetirAsync(_bayiId.Value);
                    txtBayiBilgisi.Text = bayi?.BayiAdi ?? "Bilinmeyen Bayi";
                }
                else
                {
                    txtBayiBilgisi.Text = "Ana Depo";
                }
            }
            catch (Exception ex)
            {
                txtBayiBilgisi.Text = "Ana Depo";
            }
        }

        private void CmbUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbUrun.SelectedItem is StokKarti secilenUrun)
            {
                // Ürün seçildiğinde mevcut stok bilgisini göster (opsiyonel)
            }
        }

        private void CmbUrun_KeyUp(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && cmbUrun.SelectedItem != null)
            {
                BtnEkle_Click(sender, e);
            }
        }

        private void TxtMiktar_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !IsNumeric(e.Text);
        }

        private bool IsNumeric(string text)
        {
            return int.TryParse(text, out _);
        }

        private async void BtnEkle_Click(object sender, RoutedEventArgs e)
        {
            if (cmbUrun.SelectedItem is not StokKarti secilenUrun)
            {
                MessageBox.Show("Lütfen bir ürün seçiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtMiktar.Text, out int miktar) || miktar <= 0)
            {
                MessageBox.Show("Lütfen geçerli bir miktar giriniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int hedefBayiId = _bayiId ?? 0;

            // Ana ürün ise alt ürünlerini de ekle
            if (secilenUrun.AnaUrunMu)
            {
                try
                {
                    var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(secilenUrun.StokKodu);
                    
                    // Ana ürünü ekle
                    await UrunEkleVeyaGuncelleAsync(secilenUrun, miktar, hedefBayiId);
                    
                    // Alt ürünleri ekle (her alt ürün için gerekli_adet * ana_urun_miktar kadar)
                    foreach (var altUrun in altUrunler)
                    {
                        var altUrunMiktar = altUrun.GerekliAdet * miktar;
                        await UrunEkleVeyaGuncelleAsync(altUrun, altUrunMiktar, hedefBayiId);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Alt ürünler yüklenirken hata oluştu: {ex.Message}", "Hata",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }
            else
            {
                // Alt ürün ise sadece kendisini ekle
                await UrunEkleVeyaGuncelleAsync(secilenUrun, miktar, hedefBayiId);
            }

            // Formu temizle
            cmbUrun.SelectedItem = null;
            cmbUrun.Text = "";
            txtMiktar.Text = "1";
        }

        private async System.Threading.Tasks.Task UrunEkleVeyaGuncelleAsync(StokKarti urun, int miktar, int hedefBayiId)
        {
            // Mevcut stok miktarını kontrol et
            var bayiStok = await _bayiStokRepository.BayiStokGetirAsync(hedefBayiId, urun.StokKartiId);
            var mevcutStok = bayiStok?.Miktar ?? 0;

            // Aynı ürün zaten eklenmişse miktarı güncelle
            var mevcutItem = _secilenUrunler.FirstOrDefault(x => x.StokKartiId == urun.StokKartiId);
            if (mevcutItem != null)
            {
                var yeniToplamMiktar = mevcutItem.Miktar + miktar;
                if (yeniToplamMiktar > mevcutStok)
                {
                    MessageBox.Show($"Stokta yeterli ürün bulunmamaktadır. {urun.StokAdi} - Mevcut: {mevcutStok} adet, İstenen: {yeniToplamMiktar} adet", 
                        "Yetersiz Stok", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                mevcutItem.Miktar = yeniToplamMiktar;
                dgUrunler.Items.Refresh();
            }
            else
            {
                if (miktar > mevcutStok)
                {
                    MessageBox.Show($"Stokta yeterli ürün bulunmamaktadır. {urun.StokAdi} - Mevcut: {mevcutStok} adet, İstenen: {miktar} adet", 
                        "Yetersiz Stok", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _secilenUrunler.Add(new StokCikisItem
                {
                    StokKartiId = urun.StokKartiId,
                    StokKodu = urun.StokKodu,
                    StokAdi = urun.StokAdi,
                    Miktar = miktar,
                    MevcutStok = mevcutStok,
                    AnaUrunMu = urun.AnaUrunMu,
                    UstUrunStokKodu = urun.UstUrunStokKodu
                });
            }
        }

        private void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is StokCikisItem item)
            {
                _secilenUrunler.Remove(item);
            }
        }

        private void DgUrunler_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.Column.Header.ToString() == "Çıkış Miktarı" && e.EditingElement is TextBox textBox)
            {
                if (e.Row.Item is StokCikisItem item)
                {
                    if (int.TryParse(textBox.Text, out int yeniMiktar) && yeniMiktar > 0)
                    {
                        if (yeniMiktar > item.MevcutStok)
                        {
                            MessageBox.Show($"Stokta yeterli ürün bulunmamaktadır. Mevcut: {item.MevcutStok} adet, İstenen: {yeniMiktar} adet",
                                "Yetersiz Stok", MessageBoxButton.OK, MessageBoxImage.Warning);
                            e.Cancel = true;
                            return;
                        }
                        item.Miktar = yeniMiktar;
                    }
                    else
                    {
                        MessageBox.Show("Lütfen geçerli bir miktar giriniz.", "Uyarı",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        e.Cancel = true;
                    }
                }
            }
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (_secilenUrunler.Count == 0)
            {
                MessageBox.Show("Lütfen en az bir ürün ekleyiniz.", "Uyarı",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Stok yetersizliği kontrolü
            var yetersizStoklar = _secilenUrunler.Where(x => x.StokYetersiz).ToList();
            if (yetersizStoklar.Count > 0)
            {
                var yetersizListe = string.Join("\n", yetersizStoklar.Select(x => 
                    $"{x.StokAdi} (Mevcut: {x.MevcutStok}, İstenen: {x.Miktar})"));
                MessageBox.Show($"Aşağıdaki ürünlerde yetersiz stok bulunmaktadır:\n\n{yetersizListe}", 
                    "Yetersiz Stok", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                btnKaydet.IsEnabled = false;

                int hedefBayiId = _bayiId ?? 0;

                // İrsaliye numarası oluştur
                var irsaliyeNo = await _cikisIrsaliyeRepository.SonrakiCikisIrsaliyeNoGetirAsync();
                
                var irsaliye = new CikisIrsaliye
                {
                    IrsaliyeNo = irsaliyeNo,
                    BayiId = hedefBayiId,
                    IrsaliyeTarihi = DateTime.Now
                };

                var detaylar = new List<CikisIrsaliyeDetay>();
                
                // Detayları oluştur
                foreach (var item in _secilenUrunler)
                {
                    detaylar.Add(new CikisIrsaliyeDetay
                    {
                        StokKartiId = item.StokKartiId,
                        Miktar = item.Miktar
                    });
                }

                // Çıkış irsaliyesi oluştur
                var (basarili, mesaj, irsaliyeId) = await _cikisIrsaliyeService.CikisIrsaliyesiOlusturAsync(irsaliye, detaylar);
                
                if (!basarili || !irsaliyeId.HasValue)
                {
                    MessageBox.Show($"Çıkış irsaliyesi oluşturulamadı: {mesaj}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnKaydet.IsEnabled = true;
                    return;
                }

                // İrsaliyeyi direkt tamamla (stok azaltma için)
                var (tamamlandi, tamamlandiMesaj) = await _cikisIrsaliyeService.CikisIrsaliyeTamamlaAsync(irsaliyeId.Value, _currentUser);
                
                if (tamamlandi)
                {
                    // Çıkış faturası için ayrı bir tablo yok, çıkış irsaliyesi fatura olarak kullanılıyor
                    string successMessage = $"✓ {_secilenUrunler.Count} ürün başarıyla stoktan çıkarıldı.\nÇıkış İrsaliye No: {irsaliyeNo}";
                    MessageBox.Show(successMessage, "İşlem Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                    this.DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show($"İrsaliye tamamlanamadı: {tamamlandiMesaj}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    btnKaydet.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok çıkışı yapılırken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnKaydet.IsEnabled = true;
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}

