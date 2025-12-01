using System.Text.RegularExpressions;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using PdfSharp.Drawing;
using OvrikaStokTakip.BLL;
using System.IO;
using System.Text;
using OvrikaStokTakip.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace OvrikaStokTakip.BLL
{
    public class PdfIrsaliyeService : IPdfIrsaliyeService
    {
        public async Task<(bool Basarili, string Mesaj, PdfIrsaliyeVerisi? Veri)> PdfdenVeriCekAsync(string pdfDosyaYolu, int? bayiId = null)
        {
            try
            {
                if (!File.Exists(pdfDosyaYolu))
                {
                    return (false, "PDF dosyası bulunamadı.", null);
                }

                var veri = new PdfIrsaliyeVerisi();
                var tumMetin = new StringBuilder();

                // PdfPig ile PDF'den metin çıkar (daha güvenilir)
                await Task.Run(() =>
                {
                    using (var document = UglyToad.PdfPig.PdfDocument.Open(pdfDosyaYolu))
                    {
                        foreach (var page in document.GetPages())
                        {
                            var sayfaMetni = page.Text;
                            tumMetin.AppendLine(sayfaMetni);
                        }
                    }
                });

                var birlesikMetin = tumMetin.ToString();

                // İrsaliye numarasını bul
                veri.IrsaliyeNo = IrsaliyeNoBul(birlesikMetin);

                // İrsaliye tarihini bul
                veri.IrsaliyeTarihi = IrsaliyeTarihiBul(birlesikMetin);

                // Bayi adını bul
                veri.BayiAdi = BayiAdiBul(birlesikMetin);

                // Ham satırları çıkar (tüm PDF içeriği)
                veri.HamSatirlar = HamSatirlarCikar(birlesikMetin);

                // Tablo verilerini çıkar (bayiId'ye göre farklı format)
                veri.Detaylar = TabloVerileriniCikar(birlesikMetin, bayiId);

                return (true, $"{veri.Detaylar.Count} adet ürün bulundu.", veri);
            }
            catch (Exception ex)
            {
                return (false, $"PDF okuma hatası: {ex.Message}", null);
            }
        }

        private string? IrsaliyeNoBul(string metin)
        {
            // İrsaliye No, İrsaliye No:, İrsaliye Numarası gibi pattern'ler
            var patterns = new[]
            {
                @"İrsaliye\s*[Nn]o[\.:]?\s*:?\s*([A-Z0-9\-]+)",
                @"İrsaliye\s*[Nn]umarası[\.:]?\s*:?\s*([A-Z0-9\-]+)",
                @"İrsaliye\s*:?\s*([A-Z0-9\-]+)",
                @"No[\.:]?\s*:?\s*([A-Z0-9\-]+)"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(metin, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    return match.Groups[1].Value.Trim();
                }
            }

            return null;
        }

        private DateTime? IrsaliyeTarihiBul(string metin)
        {
            // Tarih formatları: dd.MM.yyyy, dd/MM/yyyy, dd-MM-yyyy, yyyy-MM-dd
            var tarihPatterns = new[]
            {
                @"Tarih[\.:]?\s*:?\s*(\d{1,2}[\./\-]\d{1,2}[\./\-]\d{2,4})",
                @"İrsaliye\s*Tarihi[\.:]?\s*:?\s*(\d{1,2}[\./\-]\d{1,2}[\./\-]\d{2,4})",
                @"(\d{1,2}[\./\-]\d{1,2}[\./\-]\d{2,4})"
            };

            foreach (var pattern in tarihPatterns)
            {
                var matches = Regex.Matches(metin, pattern, RegexOptions.IgnoreCase);
                foreach (Match match in matches)
                {
                    if (match.Groups.Count > 1)
                    {
                        var tarihStr = match.Groups[1].Value.Trim();
                        if (DateTime.TryParse(tarihStr, out DateTime tarih))
                        {
                            return tarih;
                        }
                    }
                }
            }

            return null;
        }

        private List<PdfHamSatir> HamSatirlarCikar(string metin)
        {
            var hamSatirlar = new List<PdfHamSatir>();
            var satirlar = metin.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            int satirNo = 1;
            foreach (var satir in satirlar)
            {
                var temizSatir = satir.Trim();
                if (!string.IsNullOrWhiteSpace(temizSatir) && temizSatir.Length > 10)
                {
                    hamSatirlar.Add(new PdfHamSatir
                    {
                        SatirNo = satirNo,
                        HamVeri = temizSatir
                    });
                    satirNo++;
                }
            }

            return hamSatirlar;
        }

        private string? BayiAdiBul(string metin)
        {
            // Bayi, Tedarikçi, Firma gibi anahtar kelimeler
            var patterns = new[]
            {
                @"Bayi[\.:]?\s*:?\s*([^\n]+)",
                @"Tedarikçi[\.:]?\s*:?\s*([^\n]+)",
                @"Firma[\.:]?\s*:?\s*([^\n]+)",
                @"Gönderen[\.:]?\s*:?\s*([^\n]+)"
            };

            foreach (var pattern in patterns)
            {
                var match = Regex.Match(metin, pattern, RegexOptions.IgnoreCase);
                if (match.Success && match.Groups.Count > 1)
                {
                    var bayiAdi = match.Groups[1].Value.Trim();
                    // Satır sonlarını temizle
                    bayiAdi = Regex.Replace(bayiAdi, @"\s+", " ");
                    return bayiAdi;
                }
            }

            return null;
        }

        private List<PdfIrsaliyeDetay> TabloVerileriniCikar(string metin, int? bayiId)
        {
            var detaylar = new List<PdfIrsaliyeDetay>();
            var satirlar = metin.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            // Depo formatı için özel başlıklar
            bool depoFormati = false;
            int tabloBaslangicIndex = -1;
            
            // Her satırı kontrol et ve başlık bul
            for (int i = 0; i < satirlar.Length; i++)
            {
                var satir = satirlar[i].Trim();
                var satirLower = satir.ToLower();
                
                // Depo formatı başlıkları (Türkçe karakterlere dikkat)
                if (satirLower.Contains("malzeme") && 
                    (satirLower.Contains("kodu") || satirLower.Contains("numarası") || satirLower.Contains("tanımı")))
                {
                    depoFormati = true;
                    tabloBaslangicIndex = i + 1;
                    break;
                }
                // Sıra No başlığı
                else if (satirLower.Contains("sıra") && satirLower.Contains("no"))
                {
                    depoFormati = true;
                    tabloBaslangicIndex = i + 1;
                    break;
                }
                // Standart format başlıkları
                else if (satirLower.Contains("barkod") || satirLower.Contains("stok") || satirLower.Contains("ürün") || 
                    satirLower.Contains("miktar") || satirLower.Contains("fiyat") || satirLower.Contains("tutar"))
                {
                    tabloBaslangicIndex = i + 1;
                    break;
                }
            }

            // Başlık bulunamadıysa, 6 haneli sayı ile başlayan satırları ara (000010 gibi)
            if (tabloBaslangicIndex == -1)
            {
                for (int i = 0; i < satirlar.Length; i++)
                {
                    var satir = satirlar[i].Trim();
                    if (Regex.IsMatch(satir, @"^\d{6}\s+\d{8,14}"))
                    {
                        depoFormati = true;
                        tabloBaslangicIndex = i;
                        break;
                    }
                }
            }

            if (tabloBaslangicIndex == -1)
            {
                tabloBaslangicIndex = 0;
            }

            // Tablo satırlarını parse et
            for (int i = tabloBaslangicIndex; i < satirlar.Length; i++)
            {
                var satir = satirlar[i].Trim();
                if (string.IsNullOrWhiteSpace(satir) || satir.Length < 20) // Min 20 karakter olmalı
                    continue;

                // Depo formatına göre parse et
                PdfIrsaliyeDetay? detay = depoFormati 
                    ? SatirdanDepoDetayCikar(satir) 
                    : SatirdanDetayCikar(satir);
                
                if (detay != null)
                {
                    detaylar.Add(detay);
                }
            }

            return detaylar;
        }

        private PdfIrsaliyeDetay? SatirdanDetayCikar(string satir)
        {
            // Satırı boşluklara göre böl
            var parcalar = satir.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            
            if (parcalar.Length < 2)
                return null;

            var detay = new PdfIrsaliyeDetay();
            var sayisalParcalar = new List<decimal>();
            var metinParcalari = new List<string>();

            // Parçaları sayısal ve metin olarak ayır
            foreach (var parca in parcalar)
            {
                var temizParca = parca.Trim().Replace(".", "").Replace(",", ".");
                
                // Sayısal mı kontrol et
                if (decimal.TryParse(temizParca, out decimal sayi))
                {
                    sayisalParcalar.Add(sayi);
                }
                else
                {
                    metinParcalari.Add(parca);
                }
            }

            // Eğer sayısal parça yoksa, bu satır tablo satırı değil
            if (sayisalParcalar.Count == 0)
                return null;

            // İlk sayısal değer genellikle miktar
            if (sayisalParcalar.Count > 0)
            {
                detay.Miktar = (int)sayisalParcalar[0];
            }

            // İkinci sayısal değer birim fiyat olabilir
            if (sayisalParcalar.Count > 1)
            {
                detay.BirimFiyat = sayisalParcalar[1];
            }

            // Son sayısal değer toplam tutar olabilir
            if (sayisalParcalar.Count > 2)
            {
                detay.ToplamTutar = sayisalParcalar[sayisalParcalar.Count - 1];
            }

            // Metin parçalarından barkod, stok kodu, ürün adı çıkar
            foreach (var metin in metinParcalari)
            {
                // Barkod kontrolü (genellikle uzun sayısal string)
                if (Regex.IsMatch(metin, @"^\d{8,}$"))
                {
                    detay.Barkod = metin;
                }
                // Stok kodu (genellikle kısa alfanumerik)
                else if (Regex.IsMatch(metin, @"^[A-Z0-9]{3,10}$", RegexOptions.IgnoreCase))
                {
                    if (string.IsNullOrEmpty(detay.StokKodu))
                    {
                        detay.StokKodu = metin;
                    }
                    else if (string.IsNullOrEmpty(detay.UrunKodu))
                    {
                        detay.UrunKodu = metin;
                    }
                }
                // Ürün adı (uzun metin)
                else if (metin.Length > 3 && string.IsNullOrEmpty(detay.StokAdi))
                {
                    detay.StokAdi = metin;
                }
            }

            // Eğer stok adı hala boşsa, tüm metin parçalarını birleştir
            if (string.IsNullOrEmpty(detay.StokAdi) && metinParcalari.Count > 0)
            {
                var adParcalari = metinParcalari.Where(m => 
                    !string.Equals(m, detay.Barkod, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(m, detay.StokKodu, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(m, detay.UrunKodu, StringComparison.OrdinalIgnoreCase));
                
                detay.StokAdi = string.Join(" ", adParcalari);
            }

            // En az miktar veya stok adı olmalı
            if (detay.Miktar.HasValue || !string.IsNullOrEmpty(detay.StokAdi))
            {
                return detay;
            }

            return null;
        }


        private PdfIrsaliyeDetay? SatirdanDepoDetayCikar(string satir)
        {
            // Depo formatı: Sıra No | Malzeme Kodu | Malzeme Numarası | Malzeme Tanımı | Miktar | Birim | Sipariş Numarası | Bildirim No | SAP Belge No
            // Örnek: 000010 55555000003061 13108236 VARENA KONSOL-ŞİFONYER AYNASI 1 Adet 1104511982 9400098718
            
            if (string.IsNullOrWhiteSpace(satir))
                return null;

            var detay = new PdfIrsaliyeDetay();

            try
            {
                // Satırdan tüm kelimeleri/sayıları çıkar
                var parcalar = satir.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(p => p.Trim())
                    .Where(p => !string.IsNullOrEmpty(p))
                    .ToList();

                if (parcalar.Count < 4)
                {
                    return null;
                }

                int index = 0;

                // 1. Sıra No (6 haneli sayı, örn: 000010)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{6}$"))
                {
                    if (int.TryParse(parcalar[index], out int siraNo))
                    {
                        detay.SiraNo = siraNo;
                    }
                    index++;
                }

                // 2. Malzeme Kodu (8-14 haneli sayı, örn: 55555000003061 veya 13108236)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{8,14}$"))
                {
                    detay.MalzemeKodu = parcalar[index];
                    detay.StokKodu = parcalar[index];
                    index++;
                }

                // 3. Malzeme Numarası (8-14 haneli sayı, örn: 13108236)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{8,14}$"))
                {
                    detay.MalzemeNumarasi = parcalar[index];
                    detay.UrunKodu = parcalar[index];
                    detay.Barkod = parcalar[index];
                    index++;
                }
                // Eğer sadece bir uzun sayı varsa hem kod hem numara olarak kullan
                else if (string.IsNullOrEmpty(detay.MalzemeNumarasi) && !string.IsNullOrEmpty(detay.MalzemeKodu))
                {
                    detay.MalzemeNumarasi = detay.MalzemeKodu;
                    detay.UrunKodu = detay.MalzemeKodu;
                    detay.Barkod = detay.MalzemeKodu;
                }

                // 4. Malzeme Tanımı - sayısal değere kadar tüm kelimeleri topla
                var tanimParcalari = new List<string>();
                while (index < parcalar.Count)
                {
                    var parca = parcalar[index];
                    
                    // Eğer tek haneli sayı ise miktar olabilir
                    if (Regex.IsMatch(parca, @"^\d{1,3}$") && int.TryParse(parca, out _))
                    {
                        break;
                    }
                    
                    // "Adet" ise birim, öncesi malzeme tanımı
                    if (parca.Equals("Adet", StringComparison.OrdinalIgnoreCase))
                    {
                        break;
                    }
                    
                    tanimParcalari.Add(parca);
                    index++;
                }

                if (tanimParcalari.Count > 0)
                {
                    detay.MalzemeTanimi = string.Join(" ", tanimParcalari);
                    detay.StokAdi = detay.MalzemeTanimi;
                }

                // 5. Miktar (1-4 haneli sayı, 1000'e kadar)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{1,4}$"))
                {
                    if (int.TryParse(parcalar[index], out int miktar) && miktar < 10000)
                    {
                        detay.Miktar = miktar;
                    }
                    index++;
                }

                // 6. Birim (Adet, Kutu, vb.)
                if (index < parcalar.Count)
                {
                    var birim = parcalar[index];
                    if (birim.Equals("Adet", StringComparison.OrdinalIgnoreCase) ||
                        birim.Equals("Kutu", StringComparison.OrdinalIgnoreCase) ||
                        birim.Equals("Koli", StringComparison.OrdinalIgnoreCase) ||
                        birim.Equals("Paket", StringComparison.OrdinalIgnoreCase))
                    {
                        detay.Birim = birim;
                        index++;
                    }
                }

                // 7. Sipariş Numarası (10 haneli sayı, örn: 1104511982)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{10}$"))
                {
                    detay.SiparisNumarasi = parcalar[index];
                    index++;
                }

                // 8. Bildirim No (10 haneli sayı, örn: 9400098718)
                if (index < parcalar.Count && Regex.IsMatch(parcalar[index], @"^\d{10}$"))
                {
                    detay.BildirimNo = parcalar[index];
                    index++;
                }

                // 9. SAP Belge No (varsa kalan her şey)
                if (index < parcalar.Count)
                {
                    detay.SapBelgeNo = string.Join(" ", parcalar.Skip(index));
                }

                // En az stok kodu ve miktar olmalı
                if (!string.IsNullOrEmpty(detay.StokKodu) && detay.Miktar.HasValue && detay.Miktar > 0)
                {
                    return detay;
                }
            }
            catch
            {
                // Hata durumunda null döndür
            }

            return null;
        }

        public async Task<(bool Basarili, string Mesaj, string? DosyaYolu)> SevkIrsaliyesiPdfOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar)
        {
            try
            {
                // PDF dosyası oluştur (PdfSharp ile)
                PdfSharp.Pdf.PdfDocument document = new PdfSharp.Pdf.PdfDocument();
                document.Info.Title = $"Sevk İrsaliyesi - {irsaliye.IrsaliyeNo}";

                PdfPage page = document.AddPage();
                page.Size = PdfSharp.PageSize.A4;
                XGraphics gfx = XGraphics.FromPdfPage(page);

                // Fontlar
                XFont baslikFont = new XFont("Arial", 16);
                XFont altBaslikFont = new XFont("Arial", 12);
                XFont normalFont = new XFont("Arial", 10);
                XFont kucukFont = new XFont("Arial", 8);
                XFont tabloBaslikFont = new XFont("Arial", 9);

                double yPos = 40;
                double margin = 40;
                double pageWidth = page.Width - 2 * margin;

                // Başlık
                gfx.DrawString("SEVK İRSALİYESİ", baslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth, 30), XStringFormats.TopCenter);
                yPos += 35;

                // İrsaliye Bilgileri
                gfx.DrawString($"İrsaliye No: {irsaliye.IrsaliyeNo}", altBaslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                gfx.DrawString($"Tarih: {irsaliye.IrsaliyeTarihi:dd.MM.yyyy}", altBaslikFont, XBrushes.Black,
                    new XRect(margin + pageWidth / 2, yPos, pageWidth / 2, 20), XStringFormats.TopRight);
                yPos += 25;

                // Bayi Bilgileri
                if (irsaliye.Bayi != null)
                {
                    gfx.DrawString($"Bayi: {irsaliye.Bayi.BayiAdi}", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;

                    if (!string.IsNullOrEmpty(irsaliye.Bayi.Adres))
                    {
                        gfx.DrawString($"Adres: {irsaliye.Bayi.Adres}", normalFont, XBrushes.Black,
                            new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                        yPos += 20;
                    }

                    if (!string.IsNullOrEmpty(irsaliye.Bayi.Telefon))
                    {
                        gfx.DrawString($"Telefon: {irsaliye.Bayi.Telefon}", normalFont, XBrushes.Black,
                            new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                    }

                    if (!string.IsNullOrEmpty(irsaliye.Bayi.Email))
                    {
                        gfx.DrawString($"E-posta: {irsaliye.Bayi.Email}", normalFont, XBrushes.Black,
                            new XRect(margin + pageWidth / 2, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                    }
                    yPos += 25;
                }

                // Tablo başlığı çizgisi
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                yPos += 5;

                // Tablo başlıkları
                double col1 = margin;           // Sıra No (50)
                double col2 = col1 + 50;        // Malzeme Kodu (100)
                double col3 = col2 + 100;       // Malzeme Numarası (80)
                double col4 = col3 + 80;        // Malzeme Tanımı (180)
                double col5 = col4 + 180;       // Miktar (50)
                double col6 = col5 + 50;        // Birim (55)

                gfx.DrawString("Sıra No", tabloBaslikFont, XBrushes.Black,
                    new XRect(col1, yPos, 50, 15), XStringFormats.TopLeft);
                gfx.DrawString("Malzeme Kodu", tabloBaslikFont, XBrushes.Black,
                    new XRect(col2, yPos, 100, 15), XStringFormats.TopLeft);
                gfx.DrawString("Malzeme No", tabloBaslikFont, XBrushes.Black,
                    new XRect(col3, yPos, 80, 15), XStringFormats.TopLeft);
                gfx.DrawString("Malzeme Tanımı", tabloBaslikFont, XBrushes.Black,
                    new XRect(col4, yPos, 180, 15), XStringFormats.TopLeft);
                gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                    new XRect(col5, yPos, 50, 15), XStringFormats.TopLeft);
                gfx.DrawString("Birim", tabloBaslikFont, XBrushes.Black,
                    new XRect(col6, yPos, 55, 15), XStringFormats.TopLeft);

                yPos += 20;
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                yPos += 10;

                // Tablo satırları
                int siraNo = 1;
                foreach (var detay in detaylar)
                {
                    // Yeni sayfa kontrolü
                    if (yPos > page.Height - 100)
                    {
                        page = document.AddPage();
                        page.Size = PdfSharp.PageSize.A4;
                        gfx = XGraphics.FromPdfPage(page);
                        yPos = 40;

                        // Başlıkları tekrar çiz
                        gfx.DrawString("Sıra No", tabloBaslikFont, XBrushes.Black,
                            new XRect(col1, yPos, 50, 15), XStringFormats.TopLeft);
                        gfx.DrawString("Malzeme Kodu", tabloBaslikFont, XBrushes.Black,
                            new XRect(col2, yPos, 100, 15), XStringFormats.TopLeft);
                        gfx.DrawString("Malzeme No", tabloBaslikFont, XBrushes.Black,
                            new XRect(col3, yPos, 80, 15), XStringFormats.TopLeft);
                        gfx.DrawString("Malzeme Tanımı", tabloBaslikFont, XBrushes.Black,
                            new XRect(col4, yPos, 180, 15), XStringFormats.TopLeft);
                        gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                            new XRect(col5, yPos, 50, 15), XStringFormats.TopLeft);
                        gfx.DrawString("Birim", tabloBaslikFont, XBrushes.Black,
                            new XRect(col6, yPos, 55, 15), XStringFormats.TopLeft);

                        yPos += 20;
                        gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                        yPos += 10;
                    }

                    // Sıra No (6 haneli)
                    gfx.DrawString(siraNo.ToString("000000"), kucukFont, XBrushes.Black,
                        new XRect(col1, yPos, 50, 15), XStringFormats.TopLeft);

                    // Malzeme Kodu
                    string malzemeKodu = detay.StokKarti?.StokKodu ?? "";
                    gfx.DrawString(malzemeKodu, kucukFont, XBrushes.Black,
                        new XRect(col2, yPos, 100, 15), XStringFormats.TopLeft);

                    // Malzeme Numarası
                    string malzemeNo = detay.StokKarti?.UrunKodu ?? detay.StokKarti?.Barkod ?? "";
                    gfx.DrawString(malzemeNo, kucukFont, XBrushes.Black,
                        new XRect(col3, yPos, 80, 15), XStringFormats.TopLeft);

                    // Malzeme Tanımı (uzun ise kes)
                    string malzemeTanimi = detay.StokKarti?.StokAdi ?? "";
                    if (malzemeTanimi.Length > 35)
                        malzemeTanimi = malzemeTanimi.Substring(0, 32) + "...";
                    gfx.DrawString(malzemeTanimi, kucukFont, XBrushes.Black,
                        new XRect(col4, yPos, 180, 15), XStringFormats.TopLeft);

                    // Miktar
                    gfx.DrawString(detay.Miktar.ToString(), kucukFont, XBrushes.Black,
                        new XRect(col5, yPos, 50, 15), XStringFormats.TopLeft);

                    // Birim
                    string birim = "Adet";
                    gfx.DrawString(birim, kucukFont, XBrushes.Black,
                        new XRect(col6, yPos, 55, 15), XStringFormats.TopLeft);

                    yPos += 18;
                    siraNo++;
                }

                // Alt çizgi
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                yPos += 20;

                // Toplam bilgileri
                gfx.DrawString($"Toplam Kalem Sayısı: {detaylar.Count}", normalFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                gfx.DrawString($"Toplam Miktar: {detaylar.Sum(d => d.Miktar)}", normalFont, XBrushes.Black,
                    new XRect(margin + pageWidth / 2, yPos, pageWidth / 2, 20), XStringFormats.TopRight);
                yPos += 30;

                // Açıklama
                if (!string.IsNullOrEmpty(irsaliye.Aciklama))
                {
                    gfx.DrawString("Açıklama:", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;
                    gfx.DrawString(irsaliye.Aciklama, kucukFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 40), XStringFormats.TopLeft);
                    yPos += 50;
                }

                // Alt bilgi
                yPos = page.Height - 80;
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth / 3 - 20, yPos);
                gfx.DrawLine(XPens.Black, margin + pageWidth / 3 + 20, yPos, margin + 2 * pageWidth / 3 - 20, yPos);
                gfx.DrawLine(XPens.Black, margin + 2 * pageWidth / 3 + 20, yPos, margin + pageWidth, yPos);
                
                yPos += 5;
                gfx.DrawString("Teslim Eden", kucukFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth / 3 - 20, 15), XStringFormats.TopCenter);
                gfx.DrawString("Teslim Alan", kucukFont, XBrushes.Black,
                    new XRect(margin + pageWidth / 3 + 20, yPos, pageWidth / 3 - 40, 15), XStringFormats.TopCenter);
                gfx.DrawString("Onay", kucukFont, XBrushes.Black,
                    new XRect(margin + 2 * pageWidth / 3 + 20, yPos, pageWidth / 3 - 20, 15), XStringFormats.TopCenter);

                // PDF'i kaydet
                string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OvrikaIrsaliyeler");
                if (!Directory.Exists(klasor))
                {
                    Directory.CreateDirectory(klasor);
                }

                string dosyaAdi = $"SevkIrsaliyesi_{irsaliye.IrsaliyeNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string dosyaYolu = Path.Combine(klasor, dosyaAdi);

                await Task.Run(() => document.Save(dosyaYolu));

                return (true, $"PDF başarıyla oluşturuldu: {dosyaYolu}", dosyaYolu);
            }
            catch (Exception ex)
            {
                return (false, $"PDF oluşturma hatası: {ex.Message}", null);
            }
        }
    }
}

