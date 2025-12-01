using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using OvrikaStokTakip.BLL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class PdfOnizlemeWindow : Window
    {
        private ObservableCollection<PdfSatirViewModel> _satirlar;
        private ObservableCollection<PdfHamSatirViewModel> _hamSatirlar;
        private readonly PdfIrsaliyeVerisi _pdfVeri;
        public ObservableCollection<StokKarti> StokKartlari { get; set; }
        public ObservableCollection<PdfSatirViewModel> SecilenSatirlar { get; private set; }

        public PdfOnizlemeWindow(PdfIrsaliyeVerisi pdfVeri, ObservableCollection<StokKarti> stokKartlari)
        {
            InitializeComponent();
            
            _pdfVeri = pdfVeri;
            StokKartlari = stokKartlari;
            _satirlar = new ObservableCollection<PdfSatirViewModel>();
            _hamSatirlar = new ObservableCollection<PdfHamSatirViewModel>();
            SecilenSatirlar = new ObservableCollection<PdfSatirViewModel>();
            
            // Ham satırları yükle
            foreach (var hamSatir in pdfVeri.HamSatirlar)
            {
                var satir = new PdfHamSatirViewModel
                {
                    SatirNo = hamSatir.SatirNo,
                    HamVeri = hamSatir.HamVeri,
                    Secili = false
                };
                satir.PropertyChanged += HamSatir_PropertyChanged;
                _hamSatirlar.Add(satir);
            }
            
            // PDF verilerini viewmodel'e dönüştür
            int sira = 1;
            foreach (var detay in pdfVeri.Detaylar)
            {
                var satir = new PdfSatirViewModel
                {
                    SiraNo = detay.SiraNo ?? sira++,
                    MalzemeKodu = detay.MalzemeKodu ?? detay.StokKodu ?? "",
                    MalzemeNumarasi = detay.MalzemeNumarasi ?? detay.UrunKodu ?? "",
                    MalzemeTanimi = detay.MalzemeTanimi ?? detay.StokAdi ?? "",
                    Miktar = detay.Miktar ?? 1,
                    Birim = detay.Birim ?? "Adet",
                    SiparisNumarasi = detay.SiparisNumarasi ?? "",
                    BildirimNo = detay.BildirimNo ?? "",
                    SapBelgeNo = detay.SapBelgeNo ?? "",
                    Secili = true
                };
                
                satir.PropertyChanged += Satir_PropertyChanged;
                _satirlar.Add(satir);
            }
            
            dgHamVeri.ItemsSource = _hamSatirlar;
            dgVeriler.ItemsSource = _satirlar;
            this.DataContext = this;
            
            txtBilgi.Text = $"İrsaliye No: {pdfVeri.IrsaliyeNo ?? "Bilinmiyor"} | Tarih: {pdfVeri.IrsaliyeTarihi?.ToString("dd.MM.yyyy") ?? "Bilinmiyor"} | Bayi: {pdfVeri.BayiAdi ?? "Bilinmiyor"}";
            
            // Otomatik eşleştirme yap
            OtomatikEslestir();
            OzetBilgiGuncelle();
        }

        private void HamSatir_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Secili")
            {
                OzetBilgiGuncelle();
            }
        }

        private void Satir_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Secili" || e.PropertyName == "EslesmisStokKarti")
            {
                OzetBilgiGuncelle();
            }
        }

        private void OtomatikEslestir()
        {
            foreach (var satir in _satirlar)
            {
                // Malzeme koduna göre eşleştir
                if (!string.IsNullOrEmpty(satir.MalzemeKodu))
                {
                    var eslesen = StokKartlari.FirstOrDefault(s => 
                        s.StokKodu?.Equals(satir.MalzemeKodu, StringComparison.OrdinalIgnoreCase) == true);
                    
                    if (eslesen != null)
                    {
                        satir.EslesmisStokKarti = eslesen;
                        continue;
                    }
                }
                
                // Malzeme numarasına göre eşleştir
                if (!string.IsNullOrEmpty(satir.MalzemeNumarasi))
                {
                    var eslesen = StokKartlari.FirstOrDefault(s => 
                        s.UrunKodu?.Equals(satir.MalzemeNumarasi, StringComparison.OrdinalIgnoreCase) == true ||
                        s.Barkod?.Equals(satir.MalzemeNumarasi, StringComparison.OrdinalIgnoreCase) == true);
                    
                    if (eslesen != null)
                    {
                        satir.EslesmisStokKarti = eslesen;
                        continue;
                    }
                }
                
                // Malzeme tanımına göre kısmi eşleştir
                if (!string.IsNullOrEmpty(satir.MalzemeTanimi))
                {
                    var tanimLower = satir.MalzemeTanimi.ToLower();
                    var eslesen = StokKartlari.FirstOrDefault(s => 
                        s.StokAdi.ToLower().Contains(tanimLower) ||
                        tanimLower.Contains(s.StokAdi.ToLower()));
                    
                    if (eslesen != null)
                    {
                        satir.EslesmisStokKarti = eslesen;
                    }
                }
            }
        }

        private void OzetBilgiGuncelle()
        {
            // Null kontrolü
            if (dgHamVeri == null || txtToplamSatir == null)
                return;

            if (dgHamVeri.Visibility == Visibility.Visible)
            {
                txtToplamSatir.Text = _hamSatirlar.Count.ToString();
                txtEslesen.Text = "-";
                txtEslesmeyen.Text = "-";
                txtSecili.Text = _hamSatirlar.Count(s => s.Secili).ToString();
                txtSecimBilgi.Text = $"Ham Veri: {_hamSatirlar.Count(s => s.Secili)} / {_hamSatirlar.Count} satır seçili";
            }
            else
            {
                txtToplamSatir.Text = _satirlar.Count.ToString();
                txtEslesen.Text = _satirlar.Count(s => s.EslesmisStokKarti != null).ToString();
                txtEslesmeyen.Text = _satirlar.Count(s => s.EslesmisStokKarti == null).ToString();
                txtSecili.Text = _satirlar.Count(s => s.Secili).ToString();
                txtSecimBilgi.Text = $"Parse Edilmiş: {_satirlar.Count(s => s.Secili)} / {_satirlar.Count} satır seçili";
            }
        }

        private void CmbGorunum_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // InitializeComponent tamamlanmadan çağrılabilir, kontrol et
            if (dgHamVeri == null || dgVeriler == null)
                return;

            if (cmbGorunum.SelectedIndex == 0)
            {
                // Ham Veri
                dgHamVeri.Visibility = Visibility.Visible;
                dgVeriler.Visibility = Visibility.Collapsed;
            }
            else
            {
                // Parse Edilmiş
                dgHamVeri.Visibility = Visibility.Collapsed;
                dgVeriler.Visibility = Visibility.Visible;
            }
            OzetBilgiGuncelle();
        }

        private void BtnTumunuSec_Click(object sender, RoutedEventArgs e)
        {
            if (dgHamVeri.Visibility == Visibility.Visible)
            {
                foreach (var satir in _hamSatirlar)
                {
                    satir.Secili = true;
                }
            }
            else
            {
                foreach (var satir in _satirlar)
                {
                    satir.Secili = true;
                }
            }
            OzetBilgiGuncelle();
        }

        private void BtnSecimKaldir_Click(object sender, RoutedEventArgs e)
        {
            if (dgHamVeri.Visibility == Visibility.Visible)
            {
                foreach (var satir in _hamSatirlar)
                {
                    satir.Secili = false;
                }
            }
            else
            {
                foreach (var satir in _satirlar)
                {
                    satir.Secili = false;
                }
            }
            OzetBilgiGuncelle();
        }

        private void BtnEslestir_Click(object sender, RoutedEventArgs e)
        {
            OtomatikEslestir();
            OzetBilgiGuncelle();
            MessageBox.Show($"{_satirlar.Count(s => s.EslesmisStokKarti != null)} adet ürün eşleştirildi.", 
                "Otomatik Eşleştirme", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void DgVeriler_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            OzetBilgiGuncelle();
        }

        private void BtnAktar_Click(object sender, RoutedEventArgs e)
        {
            // Seçili satırları kontrol et
            var seciliSatirlar = _satirlar.Where(s => s.Secili).ToList();
            
            if (seciliSatirlar.Count == 0)
            {
                MessageBox.Show("Lütfen aktarmak istediğiniz satırları seçin!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            // Eşleşmeyen satırları kontrol et
            var eslesmeyen = seciliSatirlar.Where(s => s.EslesmisStokKarti == null).ToList();
            if (eslesmeyen.Count > 0)
            {
                var result = MessageBox.Show(
                    $"{eslesmeyen.Count} adet satırın stok kartı eşleşmedi. Bu satırlar aktarılmayacak.\n\nDevam etmek istiyor musunuz?",
                    "Uyarı", 
                    MessageBoxButton.YesNo, 
                    MessageBoxImage.Warning);
                
                if (result != MessageBoxResult.Yes)
                    return;
            }
            
            // Sadece eşleşenleri aktar
            SecilenSatirlar.Clear();
            foreach (var satir in seciliSatirlar.Where(s => s.EslesmisStokKarti != null))
            {
                SecilenSatirlar.Add(satir);
            }
            
            if (SecilenSatirlar.Count == 0)
            {
                MessageBox.Show("Aktarılacak geçerli satır bulunamadı!", "Uyarı", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            
            this.DialogResult = true;
            this.Close();
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }

    public class PdfSatirViewModel : INotifyPropertyChanged
    {
        private bool _secili;
        private StokKarti? _eslesmisStokKarti;

        public int SiraNo { get; set; }
        public string MalzemeKodu { get; set; } = "";
        public string MalzemeNumarasi { get; set; } = "";
        public string MalzemeTanimi { get; set; } = "";
        public int Miktar { get; set; }
        public string Birim { get; set; } = "Adet";
        public string SiparisNumarasi { get; set; } = "";
        public string BildirimNo { get; set; } = "";
        public string SapBelgeNo { get; set; } = "";

        public bool Secili
        {
            get => _secili;
            set
            {
                _secili = value;
                OnPropertyChanged(nameof(Secili));
            }
        }

        public StokKarti? EslesmisStokKarti
        {
            get => _eslesmisStokKarti;
            set
            {
                _eslesmisStokKarti = value;
                OnPropertyChanged(nameof(EslesmisStokKarti));
                OnPropertyChanged(nameof(Durum));
            }
        }

        public string Durum => EslesmisStokKarti != null ? "Eşleşti" : "Eşleşmedi";

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class PdfHamSatirViewModel : INotifyPropertyChanged
    {
        private bool _secili;

        public int SatirNo { get; set; }
        public string HamVeri { get; set; } = "";

        public bool Secili
        {
            get => _secili;
            set
            {
                _secili = value;
                OnPropertyChanged(nameof(Secili));
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

