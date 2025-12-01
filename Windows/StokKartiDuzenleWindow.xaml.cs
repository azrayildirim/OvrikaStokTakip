using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiDuzenleWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly StokKarti _stokKarti;
        private ObservableCollection<StokKarti> _anaUrunler;

        public StokKartiDuzenleWindow(StokKarti stokKarti)
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _stokKarti = stokKarti;
            _anaUrunler = new ObservableCollection<StokKarti>();
            
            cmbUstUrun.ItemsSource = _anaUrunler;
            
            LoadAnaUrunler();
            DoldurForm();
        }

        private async void LoadAnaUrunler()
        {
            try
            {
                var urunler = await _stokKartiRepository.AnaUrunleriGetirAsync();
                _anaUrunler.Clear();
                
                // Kendisi hariç ana ürünleri yükle
                foreach (var urun in urunler.Where(u => u.StokKartiId != _stokKarti.StokKartiId))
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

        private void DoldurForm()
        {
            txtStokKodu.Text = _stokKarti.StokKodu;
            txtUrunKodu.Text = _stokKarti.UrunKodu ?? "";
            txtBarkod.Text = _stokKarti.Barkod ?? "";
            txtStokAdi.Text = _stokKarti.StokAdi;
            txtAciklama.Text = _stokKarti.Aciklama ?? "";
            txtStokMiktari.Text = _stokKarti.StokMiktari.ToString();
            txtGerekliAdet.Text = _stokKarti.GerekliAdet.ToString();

            // Üst ürün seçili ise
            if (!string.IsNullOrWhiteSpace(_stokKarti.UstUrunStokKodu))
            {
                var ustUrun = _anaUrunler.FirstOrDefault(u => u.StokKodu == _stokKarti.UstUrunStokKodu);
                if (ustUrun != null)
                {
                    cmbUstUrun.SelectedItem = ustUrun;
                }
                panelGerekliAdet.Visibility = Visibility.Visible;
            }
        }

        private void CmbUstUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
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

            // Stok kodu benzersizlik kontrolü (kendi stok kartı hariç)
            if (txtStokKodu.Text.Trim() != _stokKarti.StokKodu)
            {
                var mevcutStok = await _stokKartiRepository.StokKoduIleGetirAsync(txtStokKodu.Text.Trim());
                if (mevcutStok != null)
                {
                    MessageBox.Show("Bu stok kodu zaten kullanılıyor!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtStokKodu.Focus();
                    return;
                }
            }

            // Barkod benzersizlik kontrolü (kendi stok kartı hariç)
            if (!string.IsNullOrWhiteSpace(txtBarkod.Text) && txtBarkod.Text.Trim() != _stokKarti.Barkod)
            {
                var mevcutBarkod = await _stokKartiRepository.BarkodIleGetirAsync(txtBarkod.Text.Trim());
                if (mevcutBarkod != null)
                {
                    MessageBox.Show("Bu barkod zaten kullanılıyor!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtBarkod.Focus();
                    return;
                }
            }

            // Üst ürün kontrolü
            string? ustUrunStokKodu = null;
            int gerekliAdet = 1;
            
            if (cmbUstUrun.SelectedItem is StokKarti secilenUstUrun)
            {
                ustUrunStokKodu = secilenUstUrun.StokKodu;
                
                if (ustUrunStokKodu == txtStokKodu.Text.Trim())
                {
                    MessageBox.Show("Bir ürün kendi üst ürünü olamaz!", "Uyarı", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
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
                _stokKarti.StokKodu = txtStokKodu.Text.Trim();
                _stokKarti.UrunKodu = string.IsNullOrWhiteSpace(txtUrunKodu.Text) ? null : txtUrunKodu.Text.Trim();
                _stokKarti.Barkod = string.IsNullOrWhiteSpace(txtBarkod.Text) ? null : txtBarkod.Text.Trim();
                _stokKarti.StokAdi = txtStokAdi.Text.Trim();
                _stokKarti.Aciklama = string.IsNullOrWhiteSpace(txtAciklama.Text) ? null : txtAciklama.Text.Trim();
                _stokKarti.StokMiktari = int.TryParse(txtStokMiktari.Text, out var miktar) ? miktar : 0;
                _stokKarti.UstUrunStokKodu = ustUrunStokKodu;
                _stokKarti.GerekliAdet = gerekliAdet;

                btnKaydet.IsEnabled = false;
                var basarili = await _stokKartiRepository.StokKartiGuncelleAsync(_stokKarti);
                btnKaydet.IsEnabled = true;

                if (basarili)
                {
                    MessageBox.Show("Stok kartı başarıyla güncellendi!", "Başarılı", 
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Stok kartı güncellenemedi!", "Hata", 
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                btnKaydet.IsEnabled = true;
            }
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            this.Close();
        }
    }
}

