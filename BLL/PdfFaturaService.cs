using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    // Font Sabitlerini İçeren Statik Yardımcı Sınıf
    internal static class FontConstants
    {
        public const string FILE_NAME = "OpenSans-Regular.ttf";
        public const string FAMILY_NAME = "OpenSans";
        // Font dosyasını Fonts klasörüne attığınızı varsayarak yolu belirliyoruz.
        public static readonly string FONT_PATH = Path.Combine(AppContext.BaseDirectory, "Fonts", FILE_NAME);
    }

    // Özel Statik Font Çözücü Sınıfı (IFontResolver implementasyonu)
    internal class StaticFontResolver : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic)
        {
            // Tüm font isteklerini uygulamaya gömdüğümüz font ailesine yönlendir.
            return new FontResolverInfo(FontConstants.FAMILY_NAME, isBold, isItalic);
        }

        public byte[] GetFont(string faceName)
        {
            // Dosyayı oku ve byte dizisi olarak döndür.
            if (File.Exists(FontConstants.FONT_PATH))
            {
                return File.ReadAllBytes(FontConstants.FONT_PATH);
            }

            throw new FileNotFoundException($"Font dosyası bulunamadı. Lütfen '{FontConstants.FILE_NAME}' dosyasının çıktılar klasörüne kopyalandığından ve 'Fonts' klasörüne yerleştirildiğinden emin olun.");
        }
    }

    // --- Servis Sınıfı ---
    public class PdfFaturaService
    {
        // Statik Yapıcı (Constructor)
        static PdfFaturaService()
        {
            // Codepage Kaydı
            System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

            // Font Çözücüyü Kaydetmek
            if (GlobalFontSettings.FontResolver == null)
            {
                GlobalFontSettings.FontResolver = new StaticFontResolver();
            }
        }

        // Güvenli Font Yükleyici Metot
        private XFont GetFontSafe(double size, XFontStyleEx style = XFontStyleEx.Regular)
        {
            try
            {
                // Uygulama içine gömdüğümüz fontu kullanıyoruz.
                return new XFont(FontConstants.FAMILY_NAME, size, style);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Kritik Font Yükleme Hatası: {ex.Message}");
                // Son Çare: Helvetica (PDF standardı)
                return new XFont("Helvetica", size, XFontStyleEx.Regular);
            }
        }

        // PDF Oluşturma Metodu
        public async Task<(bool Basarili, string Mesaj, string? DosyaYolu)> GirisIrsaliyesiPdfOlusturAsync(GirisFatura fatura, List<FaturaDetay> detaylar)
        {
            try
            {
                PdfDocument document = new PdfDocument();
                document.Info.Title = $"Giriş İrsaliyesi - {fatura.FaturaNo}";

                PdfPage page = document.AddPage();
                page.Size = PdfSharp.PageSize.A4;
                XGraphics gfx = XGraphics.FromPdfPage(page);

                // Fontlar - Güvenli font yükleme
                XFont baslikFont = GetFontSafe(18, XFontStyleEx.Bold);
                XFont altBaslikFont = GetFontSafe(12, XFontStyleEx.Bold);
                XFont normalFont = GetFontSafe(10);
                XFont kucukFont = GetFontSafe(8);
                XFont tabloBaslikFont = GetFontSafe(9, XFontStyleEx.Bold);

                double yPos = 40;
                double margin = 40;
                double pageWidth = page.Width - 2 * margin;

                // Başlık
                gfx.DrawString("GİRİŞ İRSALİYESİ", baslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth, 30), XStringFormats.TopCenter);
                yPos += 35;

                // Fatura Bilgileri
                gfx.DrawString($"Fatura No: {fatura.FaturaNo}", altBaslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                gfx.DrawString($"Tarih: {fatura.FaturaTarihi:dd.MM.yyyy}", altBaslikFont, XBrushes.Black,
                    new XRect(margin + pageWidth / 2, yPos, pageWidth / 2, 20), XStringFormats.TopRight);
                yPos += 25;

                if (!string.IsNullOrEmpty(fatura.IrsaliyeNo))
                {
                    gfx.DrawString($"İrsaliye No: {fatura.IrsaliyeNo}", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                // Bayi Bilgileri
                if (fatura.Bayi != null)
                {
                    yPos += 10;
                    gfx.DrawString("Bayi Bilgileri:", altBaslikFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;
                    gfx.DrawString($"Bayi Adı: {fatura.Bayi.BayiAdi}", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                yPos += 15;

                // Tablo Başlığı
                double tabloBaslangicY = yPos;
                double kolonGenislik = pageWidth / 5;
                double satirYukseklik = 25;

                // Tablo başlık arka planı
                gfx.DrawRectangle(XBrushes.LightGray, margin, yPos, pageWidth, satirYukseklik);

                // Tablo başlıkları
                gfx.DrawString("Sıra", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Stok Kodu", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Ürün Adı", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);

                yPos += satirYukseklik;

                // Tablo içeriği
                int siraNo = 1;
                int toplamUrunAdedi = 0;

                foreach (var detay in detaylar)
                {
                    // Sayfa sonu kontrolü (imza bölümü için yer bırak)
                    if (yPos + satirYukseklik > page.Height - 130)
                    {
                        // Yeni sayfa ekle
                        page = document.AddPage();
                        page.Size = PdfSharp.PageSize.A4;
                        gfx = XGraphics.FromPdfPage(page);
                        yPos = 40;

                        // Tablo başlığını tekrar çiz
                        gfx.DrawRectangle(XBrushes.LightGray, margin, yPos, pageWidth, satirYukseklik);
                        gfx.DrawString("Sıra", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Stok Kodu", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Ürün Adı", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);
                        yPos += satirYukseklik;
                    }

                    // Satır arka planı (zebra striping)
                    if (siraNo % 2 == 0)
                    {
                        gfx.DrawRectangle(XBrushes.WhiteSmoke, margin, yPos, pageWidth, satirYukseklik);
                    }

                    // Satır içeriği
                    var urunAdi = detay.StokKarti?.StokAdi ?? "Bilinmeyen Ürün";
                    if (urunAdi.Length > 30)
                    {
                        urunAdi = urunAdi.Substring(0, 27) + "...";
                    }

                    gfx.DrawString(siraNo.ToString(), normalFont, XBrushes.Black,
                        new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(detay.StokKarti?.StokKodu ?? "", normalFont, XBrushes.Black,
                        new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(urunAdi, normalFont, XBrushes.Black,
                        new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(detay.Miktar.ToString("N0"), normalFont, XBrushes.Black,
                        new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);

                    // Satır çizgisi
                    gfx.DrawLine(XPens.LightGray, margin, yPos + satirYukseklik, margin + pageWidth, yPos + satirYukseklik);

                    toplamUrunAdedi += detay.Miktar;
                    yPos += satirYukseklik;
                    siraNo++;
                }

                // Toplam satırı
                yPos += 10;
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                yPos += 10;

                // TOPLAM metni: Ürün Adı kolonunun sonunda, sağa hizalı
                gfx.DrawString("TOPLAM:", altBaslikFont, XBrushes.Black,
                    new XRect(margin + 2 * kolonGenislik, yPos, 2 * kolonGenislik - 10, 25), XStringFormats.TopRight);
                // Toplam değer: Miktar kolonunda, sağa hizalı
                gfx.DrawString(toplamUrunAdedi.ToString("N0") + " adet", altBaslikFont, XBrushes.Black,
                    new XRect(margin + 4 * kolonGenislik + 5, yPos, kolonGenislik - 10, 25), XStringFormats.TopRight);

                yPos += 30;

                // Alt bilgi - Teslim Eden ve Teslim Alan bölümleri
                // 3 satır boşluk bırak (yaklaşık 90 piksel)
                // Eğer içerik çok uzunsa yeni sayfaya geç
                if (yPos + 90 > page.Height - 20)
                {
                    page = document.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    gfx = XGraphics.FromPdfPage(page);
                    yPos = page.Height - 100;
                }
                else
                {
                    yPos = page.Height - 100;
                }
                
                double imzaBolumuGenislik = pageWidth / 2;
                double imzaBolumuYukseklik = 60;

                // Sol taraf - Teslim Eden
                gfx.DrawString("Teslim Eden", normalFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 20), XStringFormats.TopLeft);
                yPos += 20;
                
                gfx.DrawString("Ad Soyad:", kucukFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);
                yPos += 15;
                
                // İmza çizgisi
                gfx.DrawLine(XPens.Black, margin, yPos, margin + imzaBolumuGenislik - 20, yPos);
                yPos += 5;
                
                gfx.DrawString("İmza", kucukFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);

                // Sağ taraf - Teslim Alan
                yPos = page.Height - 100;
                
                gfx.DrawString("Teslim Alan", normalFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 20), XStringFormats.TopLeft);
                yPos += 20;
                
                gfx.DrawString("Ad Soyad:", kucukFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);
                yPos += 15;
                
                // İmza çizgisi
                gfx.DrawLine(XPens.Black, margin + imzaBolumuGenislik, yPos, margin + pageWidth - 20, yPos);
                yPos += 5;
                
                gfx.DrawString("İmza", kucukFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);

                // PDF'i kaydet
                string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OvrikaIrsaliyeler");
                if (!Directory.Exists(klasor))
                {
                    Directory.CreateDirectory(klasor);
                }

                string dosyaAdi = $"GirisIrsaliyesi_{fatura.FaturaNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
                string dosyaYolu = Path.Combine(klasor, dosyaAdi);

                await Task.Run(() => document.Save(dosyaYolu));

                return (true, $"PDF başarıyla oluşturuldu: {dosyaYolu}", dosyaYolu);
            }
            catch (Exception ex)
            {
                return (false, $"PDF oluşturma hatası: {ex.Message}", null);
            }
        }

        // Çıkış İrsaliyesi PDF Oluşturma Metodu
        public async Task<(bool Basarili, string Mesaj, string? DosyaYolu)> CikisIrsaliyesiPdfOlusturAsync(CikisFatura fatura, List<CikisFaturaDetay> detaylar)
        {
            try
            {
                PdfDocument document = new PdfDocument();
                document.Info.Title = $"Çıkış İrsaliyesi - {fatura.FaturaNo}";

                PdfPage page = document.AddPage();
                page.Size = PdfSharp.PageSize.A4;
                XGraphics gfx = XGraphics.FromPdfPage(page);

                // Fontlar - Güvenli font yükleme
                XFont baslikFont = GetFontSafe(18, XFontStyleEx.Bold);
                XFont altBaslikFont = GetFontSafe(12, XFontStyleEx.Bold);
                XFont normalFont = GetFontSafe(10);
                XFont kucukFont = GetFontSafe(8);
                XFont tabloBaslikFont = GetFontSafe(9, XFontStyleEx.Bold);

                double yPos = 40;
                double margin = 40;
                double pageWidth = page.Width - 2 * margin;

                // Başlık
                gfx.DrawString("ÇIKIŞ İRSALİYESİ", baslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth, 30), XStringFormats.TopCenter);
                yPos += 35;

                // Fatura Bilgileri
                gfx.DrawString($"Fatura No: {fatura.FaturaNo}", altBaslikFont, XBrushes.Black,
                    new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                gfx.DrawString($"Tarih: {fatura.FaturaTarihi:dd.MM.yyyy}", altBaslikFont, XBrushes.Black,
                    new XRect(margin + pageWidth / 2, yPos, pageWidth / 2, 20), XStringFormats.TopRight);
                yPos += 25;

                if (!string.IsNullOrEmpty(fatura.IrsaliyeNo))
                {
                    gfx.DrawString($"İrsaliye No: {fatura.IrsaliyeNo}", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth / 2, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                // Bayi Bilgileri
                if (fatura.Bayi != null)
                {
                    yPos += 10;
                    gfx.DrawString("Bayi Bilgileri:", altBaslikFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;
                    gfx.DrawString($"Bayi Adı: {fatura.Bayi.BayiAdi}", normalFont, XBrushes.Black,
                        new XRect(margin, yPos, pageWidth, 20), XStringFormats.TopLeft);
                    yPos += 20;
                }

                yPos += 15;

                // Tablo Başlığı
                double tabloBaslangicY = yPos;
                double kolonGenislik = pageWidth / 5;
                double satirYukseklik = 25;

                // Tablo başlık arka planı
                gfx.DrawRectangle(XBrushes.LightGray, margin, yPos, pageWidth, satirYukseklik);

                // Tablo başlıkları
                gfx.DrawString("Sıra", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Stok Kodu", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Ürün Adı", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                    new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);

                yPos += satirYukseklik;

                // Tablo içeriği
                int siraNo = 1;
                int toplamUrunAdedi = 0;

                foreach (var detay in detaylar)
                {
                    // Sayfa sonu kontrolü (imza bölümü için yer bırak)
                    if (yPos + satirYukseklik > page.Height - 130)
                    {
                        // Yeni sayfa ekle
                        page = document.AddPage();
                        page.Size = PdfSharp.PageSize.A4;
                        gfx = XGraphics.FromPdfPage(page);
                        yPos = 40;

                        // Tablo başlığını tekrar çiz
                        gfx.DrawRectangle(XBrushes.LightGray, margin, yPos, pageWidth, satirYukseklik);
                        gfx.DrawString("Sıra", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Stok Kodu", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Ürün Adı", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                        gfx.DrawString("Miktar", tabloBaslikFont, XBrushes.Black,
                            new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);
                        yPos += satirYukseklik;
                    }

                    // Satır arka planı (zebra striping)
                    if (siraNo % 2 == 0)
                    {
                        gfx.DrawRectangle(XBrushes.WhiteSmoke, margin, yPos, pageWidth, satirYukseklik);
                    }

                    // Satır içeriği
                    var urunAdi = detay.StokKarti?.StokAdi ?? "Bilinmeyen Ürün";
                    if (urunAdi.Length > 30)
                    {
                        urunAdi = urunAdi.Substring(0, 27) + "...";
                    }

                    gfx.DrawString(siraNo.ToString(), normalFont, XBrushes.Black,
                        new XRect(margin + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(detay.StokKarti?.StokKodu ?? "", normalFont, XBrushes.Black,
                        new XRect(margin + kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(urunAdi, normalFont, XBrushes.Black,
                        new XRect(margin + 2 * kolonGenislik + 5, yPos + 5, 2 * kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopLeft);
                    gfx.DrawString(detay.Miktar.ToString("N0"), normalFont, XBrushes.Black,
                        new XRect(margin + 4 * kolonGenislik + 5, yPos + 5, kolonGenislik - 10, satirYukseklik - 10), XStringFormats.TopCenter);

                    // Satır çizgisi
                    gfx.DrawLine(XPens.LightGray, margin, yPos + satirYukseklik, margin + pageWidth, yPos + satirYukseklik);

                    toplamUrunAdedi += detay.Miktar;
                    yPos += satirYukseklik;
                    siraNo++;
                }

                // Toplam satırı
                yPos += 10;
                gfx.DrawLine(XPens.Black, margin, yPos, margin + pageWidth, yPos);
                yPos += 10;

                // TOPLAM metni: Ürün Adı kolonunun sonunda, sağa hizalı
                gfx.DrawString("TOPLAM:", altBaslikFont, XBrushes.Black,
                    new XRect(margin + 2 * kolonGenislik, yPos, 2 * kolonGenislik - 10, 25), XStringFormats.TopRight);
                // Toplam değer: Miktar kolonunda, sağa hizalı
                gfx.DrawString(toplamUrunAdedi.ToString("N0") + " adet", altBaslikFont, XBrushes.Black,
                    new XRect(margin + 4 * kolonGenislik + 5, yPos, kolonGenislik - 10, 25), XStringFormats.TopRight);

                yPos += 30;

                // Alt bilgi - Teslim Eden ve Teslim Alan bölümleri
                // 3 satır boşluk bırak (yaklaşık 90 piksel)
                // Eğer içerik çok uzunsa yeni sayfaya geç
                if (yPos + 90 > page.Height - 20)
                {
                    page = document.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    gfx = XGraphics.FromPdfPage(page);
                    yPos = page.Height - 100;
                }
                else
                {
                    yPos = page.Height - 100;
                }
                
                double imzaBolumuGenislik = pageWidth / 2;
                double imzaBolumuYukseklik = 60;

                // Sol taraf - Teslim Eden
                gfx.DrawString("Teslim Eden", normalFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 20), XStringFormats.TopLeft);
                yPos += 20;
                
                gfx.DrawString("Ad Soyad:", kucukFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);
                yPos += 15;
                
                // İmza çizgisi
                gfx.DrawLine(XPens.Black, margin, yPos, margin + imzaBolumuGenislik - 20, yPos);
                yPos += 5;
                
                gfx.DrawString("İmza", kucukFont, XBrushes.Black,
                    new XRect(margin, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);

                // Sağ taraf - Teslim Alan
                yPos = page.Height - 100;
                
                gfx.DrawString("Teslim Alan", normalFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 20), XStringFormats.TopLeft);
                yPos += 20;
                
                gfx.DrawString("Ad Soyad:", kucukFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);
                yPos += 15;
                
                // İmza çizgisi
                gfx.DrawLine(XPens.Black, margin + imzaBolumuGenislik, yPos, margin + pageWidth - 20, yPos);
                yPos += 5;
                
                gfx.DrawString("İmza", kucukFont, XBrushes.Black,
                    new XRect(margin + imzaBolumuGenislik, yPos, imzaBolumuGenislik, 15), XStringFormats.TopLeft);

                // PDF'i kaydet
                string klasor = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OvrikaIrsaliyeler");
                if (!Directory.Exists(klasor))
                {
                    Directory.CreateDirectory(klasor);
                }

                string dosyaAdi = $"CikisIrsaliyesi_{fatura.FaturaNo}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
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