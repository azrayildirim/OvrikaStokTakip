using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private ObservableCollection<StokKarti> _anaUrunler;

        public StokKartiWindow()
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            _anaUrunler = new ObservableCollection<StokKarti>();
            
            cmbUstUrun.ItemsSource = _anaUrunler;
            LoadBayiListesi();
            LoadAnaUrunler();
        }

        public StokKartiWindow(string barcodeToPrefill) : this()
        {
            txtBarkod.Text = barcodeToPrefill;
        }

        private async Task LoadBayiListesi()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiListesi = new List<Bayi>();
                
                // Ana Depo seçeneği
                bayiListesi.Add(new Bayi { BayiId = 0, BayiAdi = "📦 Ana Depo" });
                
                // Sadece aktif bayileri ekle
                foreach (var bayi in bayiler.Where(b => b.Aktif))
                {
                    bayiListesi.Add(new Bayi 
                    { 
                        BayiId = bayi.BayiId, 
                        BayiAdi = $"🏢 {bayi.BayiAdi}" 
                    });
                }
                
                cmbBayi.ItemsSource = bayiListesi;
                cmbBayi.SelectedIndex = 0; // Varsayılan olarak Ana Depo seçili
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi listesi yüklenirken hata: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async 
        Task
LoadAnaUrunler()
        {
            try
            {
                // Seçili bayi ID'sini al
                int? seciliBayiId = null;
                if (cmbBayi.SelectedValue != null && cmbBayi.SelectedValue is int selectedBayiId)
                {
                    if (selectedBayiId > 0)
                    {
                        seciliBayiId = selectedBayiId;
                    }
                    // Eğer selectedBayiId == 0 ise Ana Depo seçili, seciliBayiId null kalır
                }

                // Tüm ana ürünleri getir
                var tumUrunler = await _stokKartiRepository.TumStokKartlariniGetirAsync();
                
                // Sadece seçili depodaki ana ürünleri filtrele
                var urunler = tumUrunler.Where(s => 
                    string.IsNullOrWhiteSpace(s.UstUrunStokKodu) // Ana ürün olmalı
                ).ToList();

                // Seçili depoya göre filtrele
                if (seciliBayiId.HasValue)
                {
                    // Belirli bir bayi seçiliyse, sadece o bayinin ürünlerini göster
                    urunler = urunler.Where(s => s.BayiId == seciliBayiId.Value).ToList();
                }
                else
                {
                    // Ana Depo seçiliyse, sadece Ana Depo'daki ürünleri göster (BayiId null veya 0)
                    urunler = urunler.Where(s => s.BayiId == null || s.BayiId == 0).ToList();
                }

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

        private  async void CmbBayi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Bayi değiştiğinde üst ürün listesini güncelle
            if (cmbBayi.SelectedValue != null)
            {
                await LoadAnaUrunler();
                // Üst ürün seçimini temizle
                cmbUstUrun.SelectedItem = null;
                cmbUstUrun.Text = "";
            }
        }

        private void CmbUstUrun_DropDownOpened(object sender, EventArgs e)
        {
            // Dropdown açıldığında tüm ürünleri göster
            // WPF'in kendi IsTextSearchEnabled özelliği arama yapacak
        }

        private void CmbUstUrun_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Üst ürün seçildiğinde gerekli adet alanını göster
            if (cmbUstUrun.SelectedItem != null || cmbUstUrun.SelectedValue != null)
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

            // Bayi seçimi zorunlu kontrolü
            if (cmbBayi.SelectedValue == null || !(cmbBayi.SelectedValue is int))
            {
                MessageBox.Show("Bayi/Depo seçimi zorunludur!", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                cmbBayi.Focus();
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
                var seciliBayiId = (int)cmbBayi.SelectedValue;
                var bayiId = seciliBayiId == 0 ? (int?)null : seciliBayiId; // 0 = Ana Depo = null

                var stokKarti = new StokKarti
                {
                    StokKodu = txtStokKodu.Text.Trim(),
                    UrunKodu = string.IsNullOrWhiteSpace(txtUrunKodu.Text) ? null : txtUrunKodu.Text.Trim(),
                    Barkod = string.IsNullOrWhiteSpace(txtBarkod.Text) ? null : txtBarkod.Text.Trim(),
                    StokAdi = txtStokAdi.Text.Trim(),
                    Aciklama = string.IsNullOrWhiteSpace(txtAciklama.Text) ? null : txtAciklama.Text.Trim(),
                    UrunAile = string.IsNullOrWhiteSpace(txtUrunAile.Text) ? null : txtUrunAile.Text.Trim(),
                    UstUrunStokKodu = ustUrunStokKodu,
                    GerekliAdet = gerekliAdet,
                    BayiId = bayiId,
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
