using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.BLL
{
    public interface IPdfIrsaliyeService
    {
        Task<(bool Basarili, string Mesaj, PdfIrsaliyeVerisi? Veri)> PdfdenVeriCekAsync(string pdfDosyaYolu, int? bayiId = null);
        Task<(bool Basarili, string Mesaj, string? DosyaYolu)> SevkIrsaliyesiPdfOlusturAsync(Irsaliye irsaliye, List<IrsaliyeDetay> detaylar);
    }

    public class PdfIrsaliyeVerisi
    {
        public string? IrsaliyeNo { get; set; }
        public DateTime? IrsaliyeTarihi { get; set; }
        public string? BayiAdi { get; set; }
        public List<PdfIrsaliyeDetay> Detaylar { get; set; } = new();
        public List<PdfHamSatir> HamSatirlar { get; set; } = new();
    }

    public class PdfHamSatir
    {
        public int SatirNo { get; set; }
        public string HamVeri { get; set; } = "";
    }

    public class PdfIrsaliyeDetay
    {
        public int? SiraNo { get; set; }
        public string? MalzemeKodu { get; set; }
        public string? MalzemeNumarasi { get; set; }
        public string? MalzemeTanimi { get; set; }
        public string? Barkod { get; set; }
        public string? StokKodu { get; set; }
        public string? UrunKodu { get; set; }
        public string? StokAdi { get; set; }
        public int? Miktar { get; set; }
        public string? Birim { get; set; }
        public decimal? MetreKup { get; set; }
        public string? SiparisNumarasi { get; set; }
        public string? BildirimNo { get; set; }
        public string? SapBelgeNo { get; set; }
        public decimal? BirimFiyat { get; set; }
        public decimal? ToplamTutar { get; set; }
    }
}

