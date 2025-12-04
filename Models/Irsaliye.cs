namespace OvrikaStokTakip.Models
{
    public class Irsaliye
    {
        public int IrsaliyeId { get; set; }
        public string IrsaliyeNo { get; set; } = string.Empty;
        public string IrsaliyeTipi { get; set; } = string.Empty; // "GELEN" veya "SEVK"
        public int BayiId { get; set; }
        public DateTime IrsaliyeTarihi { get; set; }
        public string Durum { get; set; } = "BEKLEMEDE"; // "BEKLEMEDE", "TAMAMLANDI", "IPTAL"
        public string? Aciklama { get; set; }
        public int? OlusturanKullaniciId { get; set; }
        public DateTime? OlusturmaTarihi { get; set; }
        public DateTime? TamamlanmaTarihi { get; set; }
        
        // Navigation properties
        public Bayi? Bayi { get; set; }
        public List<IrsaliyeDetay>? Detaylar { get; set; }
    }
    
    public class IrsaliyeDetay
    {
        public int IrsaliyeDetayId { get; set; }
        public int IrsaliyeId { get; set; }
        public int StokKartiId { get; set; }
        public int Miktar { get; set; }
        public string? SiparisNumarasi { get; set; }
        public string? BildirimNo { get; set; }
        public string? SapBelgeNo { get; set; }
        public string? Aciklama { get; set; }
        
        // Navigation properties
        public Irsaliye? Irsaliye { get; set; }
        public StokKarti? StokKarti { get; set; }
    }
    
    public class BayiStok
    {
        public int BayiStokId { get; set; }
        public int BayiId { get; set; }
        public int StokKartiId { get; set; }
        public int Miktar { get; set; } = 0;
        public DateTime? SonGuncellemeTarihi { get; set; }
        
        // Navigation properties
        public Bayi? Bayi { get; set; }
        public StokKarti? StokKarti { get; set; }
        
        // Display property
        public string? BayiAdi { get; set; }
    }
}

