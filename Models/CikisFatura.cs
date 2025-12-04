namespace OvrikaStokTakip.Models
{
    public class CikisFatura
    {
        public int FaturaId { get; set; }
        public int BayiId { get; set; }
        public string FaturaNo { get; set; } = string.Empty;
        public string? IrsaliyeNo { get; set; }
        public DateTime FaturaTarihi { get; set; } = DateTime.Now;
        
        // Navigation properties
        public Bayi? Bayi { get; set; }
        public List<CikisFaturaDetay>? Detaylar { get; set; }
    }
    
    public class CikisFaturaDetay
    {
        public int FaturaDetayId { get; set; }
        public int FaturaId { get; set; }
        public int StokKartiId { get; set; }
        public int Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        
        // Navigation properties
        public CikisFatura? Fatura { get; set; }
        public StokKarti? StokKarti { get; set; }
        
        // Calculated property
        public decimal Tutar => Miktar * BirimFiyat;
    }
}



