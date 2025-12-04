namespace OvrikaStokTakip.Models
{
    public class CikisIrsaliye
    {
        public int IrsaliyeId { get; set; }
        public int BayiId { get; set; }
        public string IrsaliyeNo { get; set; } = string.Empty;
        public DateTime IrsaliyeTarihi { get; set; }
        
        // Navigation properties
        public Bayi? Bayi { get; set; }
        public List<CikisIrsaliyeDetay>? Detaylar { get; set; }
    }
    
    public class CikisIrsaliyeDetay
    {
        public int IrsaliyeDetayId { get; set; }
        public int IrsaliyeId { get; set; }
        public int StokKartiId { get; set; }
        public int Miktar { get; set; }
        
        // Navigation properties
        public CikisIrsaliye? Irsaliye { get; set; }
        public StokKarti? StokKarti { get; set; }
    }
}



