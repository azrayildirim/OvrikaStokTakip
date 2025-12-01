namespace OvrikaStokTakip.Models
{
    public class Bayi
    {
        public int BayiId { get; set; }
        public string BayiAdi { get; set; } = string.Empty;
        public string? Adres { get; set; }
        public string? Telefon { get; set; }
        public string? Email { get; set; }
        public string? VergiNo { get; set; }
        public DateTime? OlusturmaTarihi { get; set; }
    }
}

