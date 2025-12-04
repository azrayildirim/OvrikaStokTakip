namespace OvrikaStokTakip.Models
{
    public class Bayi
    {
        public int BayiId { get; set; }
        public string BayiAdi { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Fax { get; set; }
        public string? Email { get; set; }
        public string? WebSitesi { get; set; }
        public string? Adres { get; set; }
        public string? VergiNo { get; set; }
        public string? VergiDairesi { get; set; }
        public string? MernisNo { get; set; }
        public string? TicaretSicilNo { get; set; }
        public bool Aktif { get; set; } = true;
        public DateTime? OlusturmaTarihi { get; set; }
        
        // Display property for DataGrid
        public string AktifDurum => Aktif ? "✅ Aktif" : "❌ Pasif";
    }
}

