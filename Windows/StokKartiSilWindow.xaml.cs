using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class StokKartiSilWindow : Window
    {
        public StokKarti StokKarti { get; private set; }
        public bool Silindi { get; private set; } = false;
        private readonly IStokKartiRepository _stokKartiRepository;

        public StokKartiSilWindow(StokKarti stokKarti)
        {
            InitializeComponent();
            StokKarti = stokKarti;
            _stokKartiRepository = new StokKartiRepository();
            LoadData();
        }

        private async void LoadData()
        {
            if (StokKarti == null) return;

            var mesaj = $"'{StokKarti.StokAdi}' stok kartını silmek istediğinize emin misiniz?\n\n";
            mesaj += $"Stok Kodu: {StokKarti.StokKodu}\n";
            
            if (!string.IsNullOrWhiteSpace(StokKarti.UrunKodu))
                mesaj += $"Ürün Kodu: {StokKarti.UrunKodu}\n";
            
            if (!string.IsNullOrWhiteSpace(StokKarti.Barkod))
                mesaj += $"Barkod: {StokKarti.Barkod}\n";

            // Eğer bu bir ana ürün ise, alt ürün sayısını göster
            if (string.IsNullOrWhiteSpace(StokKarti.UstUrunStokKodu))
            {
                try
                {
                    var altUrunler = await _stokKartiRepository.AltUrunleriGetirAsync(StokKarti.StokKodu);
                    if (altUrunler != null && altUrunler.Count > 0)
                    {
                        mesaj += $"\n⚠️  Bu bir ana üründür ve {altUrunler.Count} adet alt ürünü bulunmaktadır.\n";
                        mesaj += "Ana ürün silindiğinde, tüm alt ürünler de otomatik olarak silinecektir!";
                    }
                }
                catch
                {
                    // Hata durumunda sessizce devam et
                }
            }

            txtMesaj.Text = mesaj;
        }

        private void BtnIptal_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            this.Close();
        }

        private void BtnSil_Click(object sender, RoutedEventArgs e)
        {
            Silindi = true;
            DialogResult = true;
            this.Close();
        }
    }
}

