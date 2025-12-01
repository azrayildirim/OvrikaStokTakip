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

namespace OvrikaStokTakip.Windows
{
    public partial class BarcodeReaderWindow : Window
    {
        private HttpBarcodeListener? _listener;
        private ObservableCollection<BarcodeData> _barcodeList;
        private int _barcodeIndex = 1;

        // Adapter öğesi: gösterim ve IP
        private record AdapterItem(string Display, string Ip);

        public BarcodeReaderWindow()
        {
            InitializeComponent();
            _barcodeList = new ObservableCollection<BarcodeData>();
            BarcodeDataGrid.ItemsSource = _barcodeList;

            PopulateAdapterList();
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
                IpText.Text = "Bilinmiyor";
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
            var selected = AdapterComboBox.SelectedItem as AdapterItem;
            if (selected != null)
            {
                IpText.Text = selected.Ip;
            }
            else
            {
                IpText.Text = "Bilinmiyor";
            }
        }

        private void RefreshIpButton_Click(object sender, RoutedEventArgs e) => PopulateAdapterList();

        private void AppendLog(string line)
        {
            Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
                LogTextBox.ScrollToEnd();
            });
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int port = 8080;
                if (!int.TryParse(PortText.Text, out port))
                {
                    MessageBox.Show("Geçersiz port numarası!", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var selected = AdapterComboBox.SelectedItem as AdapterItem;
                string? bindIp = selected?.Ip;

                string? allowedIp = null;
                if (EnableSourceFilterCheck.IsChecked == true)
                {
                    var txt = SourceIpText.Text?.Trim();
                    if (!string.IsNullOrEmpty(txt)) allowedIp = txt;
                }

                _listener = new HttpBarcodeListener(port, allowedIp, bindIp);
                _listener.BarcodeReceived += OnBarcodeReceived;
                _listener.LogReceived += (s, msg) => AppendLog(msg);

                await _listener.StartAsync();

                StatusIndicator.Fill = new SolidColorBrush(Colors.Green);
                StatusText.Text = "Çalışıyor";
                StartButton.IsEnabled = false;
                StopButton.IsEnabled = true;

                AppendLog($"Listener başlatıldı. Bind IP: {bindIp ?? "0.0.0.0"}, Kaynak filtre: {(allowedIp ?? "NONE")}");

                MessageBox.Show($"Sunucu başlatıldı!\n\nAdaptör: {selected?.Display}\nBind IP: {bindIp}\nKaynak filtre: {allowedIp ?? "Tüm kaynaklar"}\nPort: {port}\n\nAndroid cihazınız bu adrese POST isteği gönderebilir.",
                    "Başarılı", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sunucu başlatılamadı: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendLog($"Başlatma hatası: {ex.Message}");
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
                    AppendLog("Listener durduruldu.");
                }

                StatusIndicator.Fill = new SolidColorBrush(Colors.Red);
                StatusText.Text = "Durduruldu";
                StartButton.IsEnabled = true;
                StopButton.IsEnabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sunucu durdurulamadı: {ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                AppendLog($"Durdurma hatası: {ex.Message}");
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

                AppendLog($"Barkod alındı: {e.Barcode} (Kaynak: {e.SourceIp})");

                if (BarcodeDataGrid.Items.Count > 0)
                {
                    BarcodeDataGrid.ScrollIntoView(BarcodeDataGrid.Items[0]);
                }
            });
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            _barcodeList.Clear();
            _barcodeIndex = 1;
            TotalCountText.Text = "0";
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
