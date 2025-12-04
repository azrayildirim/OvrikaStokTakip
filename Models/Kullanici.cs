using System;

namespace OvrikaStokTakip.Models
{
    public class Kullanici
    {
        public int? KullaniciId { get; set; }
        public string? KullaniciAdi { get; set; } = string.Empty;
        public string? SifreHash { get; set; } = string.Empty;
        public int? BayiId { get; set; }
        public int? RolId { get; set; }
        public string? BayiAdi { get; set; }
        
        // Yeni alanlar
        public string? AdSoyad { get; set; }
        public string? Telefon { get; set; }
        public string? Eposta { get; set; }
        public DateTime? OlusturulmaTarihi { get; set; }
        public DateTime? SonLoginTarihSaat { get; set; }
        public bool Aktif { get; set; } = true;
        
        // UI için computed property
        public string AktifDurum => Aktif ? "✅ Aktif" : "❌ Pasif";
    }
}
