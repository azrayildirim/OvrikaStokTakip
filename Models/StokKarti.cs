namespace OvrikaStokTakip.Models
{
    public class StokKarti
    {
        public int StokKartiId { get; set; }
        public string StokKodu { get; set; } = string.Empty;
        public string? UrunKodu { get; set; }
        public string? Barkod { get; set; }
        public string StokAdi { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public string? UrunAile { get; set; } // Ürün ailesi
        public string? UstUrunStokKodu { get; set; } // NULL veya boş ise ana ürün, değilse alt ürün
        public int GerekliAdet { get; set; } = 1; // Alt ürün ise, ana ürünü oluşturmak için gerekli adet
        public int? BayiId { get; set; } // Hangi bayiye ait olduğu (NULL ise Ana Depo)
        public DateTime? OlusturmaTarihi { get; set; }
        
        // Helper property - Ana ürün mü kontrolü
        public bool AnaUrunMu => string.IsNullOrWhiteSpace(UstUrunStokKodu);
    }
}

