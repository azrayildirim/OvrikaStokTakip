using System;
using System.Windows;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiDetayWindow : Window
    {
        private readonly IStokKartiRepository _stokKartiRepository;
        private readonly IBayiRepository _bayiRepository;
        private readonly StokKarti _stokKarti;

        public StokKartiDetayWindow(StokKarti stokKarti)
        {
            InitializeComponent();
            _stokKartiRepository = new StokKartiRepository();
            _bayiRepository = new BayiRepository();
            _stokKarti = stokKarti;
            
            LoadStokKartiData();
        }

        private async void LoadStokKartiData()
        {
            try
            {
                // Başlık
                txtBaslik.Text = _stokKarti.StokAdi;
                
                // Temel bilgiler
                txtStokKodu.Text = _stokKarti.StokKodu ?? "-";
                txtStokAdi.Text = _stokKarti.StokAdi ?? "-";
                txtUrunKodu.Text = _stokKarti.UrunKodu ?? "-";
                txtBarkod.Text = _stokKarti.Barkod ?? "-";
                txtUrunAile.Text = _stokKarti.UrunAile ?? "-";
                txtUstUrun.Text = string.IsNullOrWhiteSpace(_stokKarti.UstUrunStokKodu) ? "Ana Ürün" : _stokKarti.UstUrunStokKodu;
                txtGerekliAdet.Text = _stokKarti.UstUrunStokKodu == null ? "-" : $"x{_stokKarti.GerekliAdet}";
                
                // Tip bilgisi
                if (string.IsNullOrWhiteSpace(_stokKarti.UstUrunStokKodu))
                {
                    txtTip.Text = "Ana Ürün";
                    txtTip.Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(0x67, 0x3A, 0xB7));
                }
                else
                {
                    txtTip.Text = "Alt Ürün";
                    txtTip.Foreground = new System.Windows.Media.SolidColorBrush(
                        System.Windows.Media.Color.FromRgb(0x9C, 0x27, 0xB0));
                }
                
                // Açıklama
                txtAciklama.Text = string.IsNullOrWhiteSpace(_stokKarti.Aciklama) ? "-" : _stokKarti.Aciklama;
                
                // Kayıt tarihi
                if (_stokKarti.OlusturmaTarihi.HasValue)
                {
                    txtKayitTarihi.Text = _stokKarti.OlusturmaTarihi.Value.ToString("dd.MM.yyyy HH:mm");
                }
                else
                {
                    txtKayitTarihi.Text = "-";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Stok kartı bilgileri yüklenirken hata oluştu: {ex.Message}", "Hata",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

