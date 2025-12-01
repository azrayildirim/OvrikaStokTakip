using OvrikaStokTakip.DAL;
using OvrikaStokTakip.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace OvrikaStokTakip.BLL
{
    public class StokAlimAnalizSonucu
    {
        public List<AnalizUrunItem> TamamlananUrunler { get; set; } = new();
        public List<AnalizUrunItem> BasitUrunler { get; set; } = new();
        public List<AnalizParcaItem> EksikParcalar { get; set; } = new();
    }

    public class AnalizUrunItem
    {
        public StokKarti StokKarti { get; set; }
        public int Adet { get; set; }
        public string Durum { get; set; } // "Tamamlandı", "Eksik Parça" vs.
        public List<string> KullanilanBarkodlar { get; set; } = new();
    }

    public class AnalizParcaItem
    {
        public StokKarti Parca { get; set; }
        public int MevcutAdet { get; set; }
        public string AnaUrunStokKodu { get; set; }
    }

    public class StokAlimService
    {
        private readonly IStokKartiRepository _stokKartiRepository;

        public StokAlimService(IStokKartiRepository stokKartiRepository)
        {
            _stokKartiRepository = stokKartiRepository;
        }

        public async Task<StokAlimAnalizSonucu> AnalyzeBarcodesAsync(List<string> barcodes)
        {
            var result = new StokAlimAnalizSonucu();
            var barcodeCounts = barcodes.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            
            // 1. Tüm barkodların stok kartlarını çek
            var scannedCards = new List<StokKarti>();
            foreach (var barcode in barcodeCounts.Keys)
            {
                var card = await _stokKartiRepository.BarkodIleGetirAsync(barcode);
                if (card != null)
                {
                    scannedCards.Add(card);
                }
            }

            // 2. Gruplama: Parçalar ve Basit Ürünler
            var parts = scannedCards.Where(c => !string.IsNullOrEmpty(c.UstUrunStokKodu)).ToList();
            var simpleProducts = scannedCards.Where(c => string.IsNullOrEmpty(c.UstUrunStokKodu)).ToList();

            // 3. Basit Ürünleri Ekle
            foreach (var simple in simpleProducts)
            {
                if (barcodeCounts.TryGetValue(simple.Barkod, out int count))
                {
                    result.BasitUrunler.Add(new AnalizUrunItem
                    {
                        StokKarti = simple,
                        Adet = count,
                        Durum = "Hazır",
                        KullanilanBarkodlar = Enumerable.Repeat(simple.Barkod, count).ToList()
                    });
                }
            }

            // 4. Parçaları Analiz Et
            var partsByParent = parts.GroupBy(p => p.UstUrunStokKodu);

            foreach (var parentGroup in partsByParent)
            {
                string parentStokKodu = parentGroup.Key;
                var parentCard = await _stokKartiRepository.StokKoduIleGetirAsync(parentStokKodu);

                if (parentCard == null) continue; // Ana ürün bulunamadıysa atla

                var allSiblings = await _stokKartiRepository.AltUrunleriGetirAsync(parentStokKodu);
                
                // Her bir sibling için elimizde kaç tane var?
                var availableParts = new Dictionary<string, int>(); // StokKodu -> Count
                foreach (var sibling in allSiblings)
                {
                    // Bu sibling'in barkodu tarananlar arasında var mı?
                    var scannedSibling = scannedCards.FirstOrDefault(c => c.StokKodu == sibling.StokKodu);
                    int count = 0;
                    if (scannedSibling != null && !string.IsNullOrEmpty(scannedSibling.Barkod))
                    {
                        barcodeCounts.TryGetValue(scannedSibling.Barkod, out count);
                    }
                    availableParts[sibling.StokKodu] = count;
                }
                
                // Eğer hiçbir parça taranmamışsa, bu ana ürün için devam etme
                if (availableParts.Values.All(c => c == 0))
                {
                    continue;
                }

                // Kaç tam set oluşturabiliriz?
                int maxSets = int.MaxValue;
                foreach (var sibling in allSiblings)
                {
                    int neededPerSet = sibling.GerekliAdet;
                    int available = availableParts.ContainsKey(sibling.StokKodu) ? availableParts[sibling.StokKodu] : 0;
                    
                    if (neededPerSet > 0)
                    {
                        int setsForThisPart = available / neededPerSet;
                        if (setsForThisPart < maxSets) maxSets = setsForThisPart;
                    }
                }

                if (maxSets == int.MaxValue) maxSets = 0;

                // Tamamlanan setleri ekle
                if (maxSets > 0)
                {
                    // Kullanılan barkodları hesapla
                    var kullanilanBarkodlar = new List<string>();
                    foreach (var sibling in allSiblings)
                    {
                        if (availableParts.ContainsKey(sibling.StokKodu))
                        {
                            var scannedSibling = scannedCards.FirstOrDefault(c => c.StokKodu == sibling.StokKodu);
                            if (scannedSibling != null && !string.IsNullOrEmpty(scannedSibling.Barkod))
                            {
                                // Her bir tamamlanan ürün için gerekli parça adedi kadar barkod ekle
                                int kullanilacakAdet = maxSets * sibling.GerekliAdet;
                                for (int i = 0; i < kullanilacakAdet; i++)
                                {
                                    kullanilanBarkodlar.Add(scannedSibling.Barkod);
                                }
                            }
                            availableParts[sibling.StokKodu] -= (maxSets * sibling.GerekliAdet);
                        }
                    }

                    result.TamamlananUrunler.Add(new AnalizUrunItem
                    {
                        StokKarti = parentCard,
                        Adet = maxSets,
                        Durum = "Tamamlandı",
                        KullanilanBarkodlar = kullanilanBarkodlar
                    });
                }

                // Artan parçaları raporla (tamamlanamayan parçalar)
                // Eğer hiç set tamamlanamadıysa, tüm taranan parçalar eksik parça olarak gösterilir
                if (maxSets == 0)
                {
                    // Hiç set tamamlanamadıysa, tüm taranan parçalar eksik parça olarak gösterilir
                    foreach (var sibling in allSiblings)
                    {
                        int totalAvailable = availableParts.ContainsKey(sibling.StokKodu) ? availableParts[sibling.StokKodu] : 0;
                        if (totalAvailable > 0)
                        {
                            result.EksikParcalar.Add(new AnalizParcaItem
                            {
                                Parca = sibling,
                                MevcutAdet = totalAvailable,
                                AnaUrunStokKodu = parentStokKodu
                            });
                        }
                    }
                }
                else
                {
                    // Bazı setler tamamlandı, artan parçaları göster (tamamlanamayan kısım)
                    foreach (var sibling in allSiblings)
                    {
                        int remaining = availableParts.ContainsKey(sibling.StokKodu) ? availableParts[sibling.StokKodu] : 0;
                        if (remaining > 0)
                        {
                            result.EksikParcalar.Add(new AnalizParcaItem
                            {
                                Parca = sibling,
                                MevcutAdet = remaining,
                                AnaUrunStokKodu = parentStokKodu
                            });
                        }
                    }
                }
            }

            return result;
        }
    }
}
