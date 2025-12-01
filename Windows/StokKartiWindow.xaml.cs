using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private ObservableCollection<StokKarti> _anaUrunler;

        public StokKartiWindow()
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _anaUrunler = new ObservableCollection<StokKarti>();
            
            cmbUstUrun.ItemsSource = _anaUrunler;
            LoadAnaUrunler();
        }

        public StokKartiWindow(string barcodeToPrefill) : this()
        {
            txtBarkod.Text = barcodeToPrefill;
        }

        private async void LoadAnaUrunler()
        {
            try
            {
                var urunler = await _stokKartiRepository.AnaUrunleriGetirAsync();
                _anaUrunler.Clear();
                foreach (var urun in urunler)
                {
                    _anaUrunler.Add(urun);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ana ürünler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbUstUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Üst ürün seçildiğinde gerekli adet alanını göster
            if (cmbUstUrun.SelectedItem != null)
            {
                panelGerekliAdet.Visibility = Visibility.Visible;
            }
            else
            {
                panelGerekliAdet.Visibility = Visibility.Collapsed;
                txtGerekliAdet.Text = "1";
            }
        }

        private void ChkAnaUrun_Checked(object sender, RoutedEventArgs e)
        {
            if (panelUstUrun != null)
                panelUstUrun.Visibility = Visibility.Collapsed;
            
            if (cmbUstUrun != null)
                cmbUstUrun.SelectedItem = null;
                
            if (panelGerekliAdet != null)
                panelGerekliAdet.Visibility = Visibility.Collapsed;
        }

        private void ChkAnaUrun_Unchecked(object sender, RoutedEventArgs e)
        {
            if (panelUstUrun != null)
                panelUstUrun.Visibility = Visibility.Visible;
        }

        private async void BtnKaydet_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtStokKodu.Text))
            {
                MessageBox.Show("Stok kodu boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtStokKodu.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtStokAdi.Text))
            {
                MessageBox.Show("Stok adı boş olamaz!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtStokAdi.Focus();
                return;
            }

            // Stok kodu benzersizlik kontrolü
            var mevcutStok = await _stokKartiRepository.StokKoduIleGetirAsync(txtStokKodu.Text.Trim());
            if (mevcutStok != null)
            {
                MessageBox.Show("Bu stok kodu zaten kullanılıyor!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtStokKodu.Focus();
                return;
            }

            // Barkod benzersizlik kontrolü
            if (!string.IsNullOrWhiteSpace(txtBarkod.Text))
            {
                var mevcutBarkod = await _stokKartiRepository.BarkodIleGetirAsync(txtBarkod.Text.Trim());
                if (mevcutBarkod != null)
                {
                    MessageBox.Show("Bu barkod zaten kullanılıyor!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtBarkod.Focus();
                    return;
                }
            }

            // Üst ürün kontrolü - eğer seçildiyse, o ürünün var olduğunu kontrol et
            string? ustUrunStokKodu = null;
            int gerekliAdet = 1;
            
            if (cmbUstUrun.SelectedItem is StokKarti secilenUstUrun)
            {
                ustUrunStokKodu = secilenUstUrun.StokKodu;
                
                // Kendi kendine üst ürün olamaz kontrolü
                if (ustUrunStokKodu == txtStokKodu.Text.Trim())
                {
                    MessageBox.Show("Bir ürün kendi üst ürünü olamaz!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                // Gerekli adet kontrolü
                if (!int.TryParse(txtGerekliAdet.Text, out gerekliAdet) || gerekliAdet <= 0)
                {
                    MessageBox.Show("Gerekli adet 1 veya daha büyük bir sayı olmalıdır!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtGerekliAdet.Focus();
                    return;
                }
            }

            try
            {
                var stokKarti = new StokKarti
                {
                    StokKodu = txtStokKodu.Text.Trim(),
                    UrunKodu = string.IsNullOrWhiteSpace(txtUrunKodu.Text) ? null : txtUrunKodu.Text.Trim(),
                    Barkod = string.IsNullOrWhiteSpace(txtBarkod.Text) ? null : txtBarkod.Text.Trim(),
                    StokAdi = txtStokAdi.Text.Trim(),
                    Aciklama = string.IsNullOrWhiteSpace(txtAciklama.Text) ? null : txtAciklama.Text.Trim(),
                    StokMiktari = int.TryParse(txtStokMiktari.Text, out var miktar) ? miktar : 0,
                    UstUrunStokKodu = ustUrunStokKodu,
                    GerekliAdet = gerekliAdet,
                    OlusturmaTarihi = DateTime.Now
                };

                btnKaydet.IsEnabled = false;
                var stokKartiId = await _stokKartiRepository.StokKartiEkleAsync(stokKarti);
                btnKaydet.IsEnabled = true;

                var urunTipi = string.IsNullOrWhiteSpace(ustUrunStokKodu) ? "Ana ürün" : "Alt ürün";
                MessageBox.Show($"{urunTipi} başarıyla oluşturuldu!\nStok Kartı ID: {stokKartiId}", 
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                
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
