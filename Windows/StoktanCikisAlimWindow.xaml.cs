using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using OvrikaStokTakip.Models;
using OvrikaStokTakip.Services;
using OvrikaStokTakip.DAL;

namespace OvrikaStokTakip.Windows
{
    public partial class StoktanCikisAlimWindow : Window
    {
        private HttpBarcodeListener? _listener;
        private ObservableCollection<BarcodeData> _barcodeList;
        private int _barcodeIndex = 1;
        private readonly Kullanici _currentUser;
        private readonly IBayiRepository _bayiRepository;
        private ObservableCollection<Bayi> _bayiler;

        // Adapter öğesi: gösterim ve IP
        private record AdapterItem(string Display, string Ip);

        public StoktanCikisAlimWindow(Kullanici currentUser)
        {
            InitializeComponent();
            _currentUser = currentUser;
            _barcodeList = new ObservableCollection<BarcodeData>();
            BarcodeDataGrid.ItemsSource = _barcodeList;

            PopulateAdapterList();
            _bayiRepository = new BayiRepository();
            _bayiler = new ObservableCollection<Bayi>();
            LoadBayiler();
        }

        private async void LoadBayiler()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                _bayiler.Clear();
                
                // Sadece aktif bayileri ekle
                foreach (var bayi in bayiler.Where(b => b.Aktif == true))
                {
                    _bayiler.Add(bayi);
                }

                cmbBayi.ItemsSource = _bayiler;
                cmbBayi.SelectedIndex = -1; // Varsayılan seçim yok, kullanıcı seçmeli
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayiler yüklenirken hata oluştu: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void PopulateAdapterList()
        {
            try
            {
                var items = GetAdapterItems();
                AdapterComboBox.ItemsSource = items;

                // Varsayılan: 192.168.* içeren ilk adaptörü seç
                var preferred = items.FirstOrDefault(i => i.Ip.StartsWith("192.168."));
                if (preferred != null)
                {
                    AdapterComboBox.SelectedItem = preferred;
                }
                else if (items.Any())
                {
                    AdapterComboBox.SelectedIndex = 0;
                }

                UpdateSelectedIpDisplay();
            }
            catch
            {
                AdapterComboBox.ItemsSource = Array.Empty<AdapterItem>();
            }
        }

        private AdapterItem[] GetAdapterItems()
        {
            try
            {
                var candidates = NetworkInterface.GetAllNetworkInterfaces()
                    .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                                 (ni.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ||
                                  ni.NetworkInterfaceType == NetworkInterfaceType.Ethernet))
                    .OrderByDescending(ni => ni.GetIPProperties().GatewayAddresses.Count > 0 ? 1 : 0)
                    .ToList();

                var items = candidates
                    .SelectMany(ni =>
                    {
                        var name = ni.Name;
                        var desc = ni.Description;
                        return ni.GetIPProperties().UnicastAddresses
                            .Where(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            .Select(u => new AdapterItem($"{name} ({desc}) - {u.Address}", u.Address.ToString()));
                    })
                    .Where(a =>
                    {
                        try
                        {
                            var bytes = IPAddress.Parse(a.Ip).GetAddressBytes();
                            if (bytes.Length == 4 && bytes[0] == 169 && bytes[1] == 254) return false; // APIPA
                            if (IPAddress.IsLoopback(IPAddress.Parse(a.Ip))) return false;
                        }
                        catch { return false; }
                        return true;
                    })
                    .ToArray();

                if (!items.Any())
                {
                    // Fallback: tüm arayüzlerden al
                    items = NetworkInterface.GetAllNetworkInterfaces()
                        .SelectMany(ni => ni.GetIPProperties().UnicastAddresses
                            .Where(u => u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
                            .Select(u => new AdapterItem($"{ni.Name} ({ni.Description}) - {u.Address}", u.Address.ToString())))
                        .Where(a =>
                        {
                            try
                            {
                                var bytes = IPAddress.Parse(a.Ip).GetAddressBytes();
                                if (bytes.Length == 4 && bytes[0] == 169 && bytes[1] == 254) return false;
                                if (IPAddress.IsLoopback(IPAddress.Parse(a.Ip))) return false;
                            }
                            catch { return false; }
                            return true;
                        })
                        .ToArray();
                }

                return items;
            }
            catch
            {
                return Array.Empty<AdapterItem>();
            }
        }

        private void AdapterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSelectedIpDisplay();
        }

        private void UpdateSelectedIpDisplay()
        {
            // IP gösterimi kaldırıldı
        }

        private void RefreshIpButton_Click(object sender, RoutedEventArgs e) => PopulateAdapterList();

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int port = 8080;
                
                var selected = AdapterComboBox.SelectedItem as AdapterItem;
                string? bindIp = selected?.Ip;

                string? allowedIp = null;

                _listener = new HttpBarcodeListener(port, allowedIp, bindIp);
                _listener.BarcodeReceived += OnBarcodeReceived;
                
                await _listener.StartAsync();

                StatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                StatusText.Text = "Çalışıyor";
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;

                MessageBox.Show("Barkod okuyucu ile çalışmaya başlayabilirsiniz.",
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sunucu başlatılamadı: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void StopButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_listener != null)
                {
                    await _listener.StopAsync();
                    _listener.BarcodeReceived -= OnBarcodeReceived;
                    _listener = null;
                }

                StatusIndicator.Fill = new SolidColorBrush(Colors.Red);
                StatusText.Text = "Durduruldu";
                StartButton.IsEnabled = true;
                StopButton.IsEnabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sunucu durdurulamadı: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnBarcodeReceived(object? sender, BarcodeReceivedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                var barcodeData = new BarcodeData
                {
                    Index = _barcodeIndex++,
                    Barcode = e.Barcode,
                    Timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    SourceIp = e.SourceIp
                };

                _barcodeList.Insert(0, barcodeData);
                TotalCountText.Text = _barcodeList.Count.ToString();

                if (BarcodeDataGrid.Items.Count > 0)
                {
                    BarcodeDataGrid.ScrollIntoView(BarcodeDataGrid.Items[0]);
                }
            });
        }

        private void DeleteBarcode_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is BarcodeData data)
            {
                _barcodeList.Remove(data);
                TotalCountText.Text = _barcodeList.Count.ToString();
                
                // İndeksleri yeniden düzenle (opsiyonel)
                int index = _barcodeList.Count;
                foreach (var item in _barcodeList.Reverse())
                {
                    item.Index = _barcodeList.Count - index + 1;
                    index--;
                }
            }
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            _barcodeList.Clear();
            _barcodeIndex = 1;
            TotalCountText.Text = "0";
        }

        private void BtnStoktanCikar_Click(object sender, RoutedEventArgs e)
        {
            if (_barcodeList.Count == 0)
            {
                MessageBox.Show("Listede barkod bulunmamaktadır.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Depo seçimi zorunlu
            if (cmbBayi.SelectedItem is not Bayi secilenBayi || secilenBayi.BayiId == 0)
            {
                MessageBox.Show("Lütfen bir depo seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int secilenBayiId = secilenBayi.BayiId;

            // Barkod listesinin kopyasını gönder - işlenenleri sonra kaldıracağız
            var barcodeListCopy = _barcodeList.ToList();
            var stoktanCikisEkleWindow = new StoktanCikisEkleWindow(barcodeListCopy, _currentUser, secilenBayiId);
            stoktanCikisEkleWindow.Owner = this;
            var dialogResult = stoktanCikisEkleWindow.ShowDialog();
            
            // Dialog kapatıldıktan sonra işlenen barkodları ana listeden kaldır
            if (dialogResult == true && stoktanCikisEkleWindow.ProcessedBarcodes != null && stoktanCikisEkleWindow.ProcessedBarcodes.Count > 0)
            {
                // İşlenen barkodları ana listeden kaldır
                var processedBarcodes = stoktanCikisEkleWindow.ProcessedBarcodes;
                var itemsToRemove = _barcodeList.Where(b => processedBarcodes.Contains(b.Barcode)).ToList();
                
                foreach (var item in itemsToRemove)
                {
                    _barcodeList.Remove(item);
                }
                
                // Toplam sayıyı güncelle
                TotalCountText.Text = _barcodeList.Count.ToString();
                
                // Eğer tüm barkodlar işlendiyse kullanıcıya bilgi ver
                if (_barcodeList.Count == 0)
                {
                    MessageBox.Show("Tüm barkodlar başarıyla işlendi ve listeden kaldırıldı.", 
                        "Bilgi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void BtnManuelCikis_Click(object sender, RoutedEventArgs e)
        {
            // Depo seçimi zorunlu
            if (cmbBayi.SelectedItem is not Bayi secilenBayi || secilenBayi.BayiId == 0)
            {
                MessageBox.Show("Lütfen bir depo seçiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int secilenBayiId = secilenBayi.BayiId;

            var stoktanCikisWindow = new StoktanCikisWindow(_currentUser, secilenBayiId);
            stoktanCikisWindow.Owner = this;
            stoktanCikisWindow.ShowDialog();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        protected override async void OnClosed(EventArgs e)
        {
            if (_listener != null)
            {
                await _listener.StopAsync();
            }
            base.OnClosed(e);
        }
    }
}



