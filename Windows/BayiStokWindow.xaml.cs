using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Windows
{
    public partial class BayiStokWindow : Window
    {
        private readonly IBayiStokRepository _bayiStokRepository;
        private readonly IBayiRepository _bayiRepository;
        private ObservableCollection<BayiStok> _bayiStoklar;
        private ObservableCollection<Bayi> _bayiler;

        public BayiStokWindow()
        {
            InitializeComponent();
            _bayiStokRepository = new BayiStokRepository();
            _bayiRepository = new BayiRepository();
            
            _bayiStoklar = new ObservableCollection<BayiStok>();
            _bayiler = new ObservableCollection<Bayi>();
            
            dgBayiStoklar.ItemsSource = _bayiStoklar;
            cmbBayi.ItemsSource = _bayiler;
            
            LoadBayiler();
        }

        private async void LoadBayiler()
        {
            try
            {
                var bayiler = await _bayiRepository.TumBayileriGetirAsync();
                _bayiler.Clear();
                foreach (var bayi in bayiler)
                {
                    _bayiler.Add(bayi);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayiler yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void CmbBayi_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbBayi.SelectedItem is Bayi secilenBayi)
            {
                await LoadBayiStoklari(secilenBayi.BayiId);
            }
            else
            {
                _bayiStoklar.Clear();
            }
        }

        private async Task LoadBayiStoklari(int bayiId)
        {
            try
            {
                var stoklar = await _bayiStokRepository.BayiStoklariniGetirAsync(bayiId);
                _bayiStoklar.Clear();
                foreach (var stok in stoklar)
                {
                    _bayiStoklar.Add(stok);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Bayi stokları yüklenirken hata oluştu: {ex.Message}", "Hata", 
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnYenile_Click(object sender, RoutedEventArgs e)
        {
            if (cmbBayi.SelectedItem is Bayi secilenBayi)
            {
                LoadBayiStoklari(secilenBayi.BayiId);
            }
        }
    }
}

