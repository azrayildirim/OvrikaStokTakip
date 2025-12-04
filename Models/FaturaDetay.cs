namespace OvrikaStokTakip.Models
{
    public class FaturaDetay
    {
        public int FaturaDetayId { get; set; }
        public int FaturaId { get; set; }
        public int StokKartiId { get; set; }
        public int Miktar { get; set; }
        public decimal BirimFiyat { get; set; }
        
        // Navigation properties
        public GirisFatura? Fatura { get; set; }
        public StokKarti? StokKarti { get; set; }
        
        // Calculated property
        public decimal Tutar => Miktar * BirimFiyat;
    }
}

