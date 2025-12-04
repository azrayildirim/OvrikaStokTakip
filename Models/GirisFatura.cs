namespace OvrikaStokTakip.Models
{
    public class GirisFatura
    {
        public int FaturaId { get; set; }
        public int BayiId { get; set; }
        public string FaturaNo { get; set; } = string.Empty;
        public string? IrsaliyeNo { get; set; }
        public DateTime FaturaTarihi { get; set; } = DateTime.Now;
        
        // Navigation properties
        public Bayi? Bayi { get; set; }
        public List<FaturaDetay>? Detaylar { get; set; }
    }
}

