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
    public partial class IrsaliyeListesiWindow : Window
    {
        private readonly IIrsaliyeRepository _irsaliyeRepository;
        private readonly IIrsaliyeService _irsaliyeService;
        private readonly IBayiRepository _bayiRepository;
        private ObservableCollection<Irsaliye> _irsaliyeler;
        private string _aktifFiltre = "TUMU";
        private readonly Kullanici _currentUser;

        public IrsaliyeListesiWindow(Kullanici currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _irsaliyeRepository = new IrsaliyeRepository();
            _irsaliyeService = new IrsaliyeService(
                _irsaliyeRepository,
                new BayiStokRepository(),
                new StokKartiRepository(),
                new StokHareketRepository());
            _bayiRepository = new BayiRepository();
            
            _irsaliyeler = new ObservableCollection<Irsaliye>();
            dgIrsaliyeler.ItemsSource = _irsaliyeler;
            
            cmbFiltre.SelectedIndex = 0;
            LoadIrsaliyeler();
        }

        private async void LoadIrsaliyeler()
        {
            try
            {
                List<Irsaliye> irsaliyeler;
                
                switch (_aktifFiltre)
                {
                    case "GELEN":
                        irsaliyeler = await _irsaliyeRepository.IrsaliyeTipiIleGetirAsync("GELEN");
                        break;
                    case "SEVK":
                        irsaliyeler = await _irsaliyeRepository.IrsaliyeTipiIleGetirAsync("SEVK");
                        break;
                    case "BEKLEMEDE":
                        irsaliyeler = await _irsaliyeRepository.TumIrsaliyeleriGetirAsync();
                        irsaliyeler = irsaliyeler.Where(i => i.Durum == "BEKLEMEDE").ToList();
                        break;
                    case "TAMAMLANDI":
                        irsaliyeler = await _irsaliyeRepository.TumIrsaliyeleriGetirAsync();
                        irsaliyeler = irsaliyeler.Where(i => i.Durum == "TAMAMLANDI").ToList();
                        break;
                    default:
                        irsaliyeler = await _irsaliyeRepository.TumIrsaliyeleriGetirAsync();
                        break;
                }

                // Bayi bilgilerini yükle
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                var bayiDict = bayiler.ToDictionary(b => b.BayiId);

                _irsaliyeler.Clear();
                foreach (var irsaliye in irsaliyeler)
                {
                    if (bayiDict.TryGetValue(irsaliye.BayiId, out var bayi))
                    {
                        irsaliye.Bayi = bayi;
                    }
                    _irsaliyeler.Add(irsaliye);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"İrsaliyeler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbFiltre.SelectedItem is ComboBoxItem item && item.Tag is string filtre)
            {
                _aktifFiltre = filtre;
                LoadIrsaliyeler();
            }
        }

        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            LoadIrsaliyeler();
        }

        private void DgIrsaliyeler_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgIrsaliyeler.SelectedItem is Irsaliye irsaliye)
            {
                BtnDetay_Click(sender, new RoutedEventArgs());
            }
        }

        private async void BtnDetay_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int irsaliyeId)
            {
                try
                {
                    var irsaliye = await _irsaliyeRepository.IrsaliyeIdIleGetirAsync(irsaliyeId);
                    if (irsaliye != null)
                    {
                        var detaylar = await _irsaliyeRepository.IrsaliyeDetaylariniGetirAsync(irsaliyeId);
                        irsaliye.Detaylar = detaylar;
                        
                        var bayi = await _bayiRepository.BayiIdIleGetirAsync(irsaliye.BayiId);
                        irsaliye.Bayi = bayi;

                        var irsaliyeDetayWindow = new IrsaliyeDetayWindow(irsaliye);
                        irsaliyeDetayWindow.Owner = this;
                        irsaliyeDetayWindow.ShowDialog();
                        
                        LoadIrsaliyeler();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async void BtnTamamla_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is int irsaliyeId)
            {
                var result = MessageBox.Show(
                    "Bu irsaliyeyi tamamlamak istediğinize emin misiniz?\n\n" +
                    "Gelen irsaliye: Bayi stoklarına eklenecek\n" +
                    "Sevk irsaliyesi: Bayi stoklarından düşülecek",
                    "İrsaliye Tamamla", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        var (basarili, mesaj) = await _irsaliyeService.IrsaliyeTamamlaAsync(irsaliyeId, _currentUser);
                        
                        if (basarili)
                        {
                            MessageBox.Show(mesaj, "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
                            LoadIrsaliyeler();
                        }
                        else
                        {
                            MessageBox.Show(mesaj, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Hata: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
        }
    }
}

