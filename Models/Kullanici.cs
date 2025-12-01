namespace OvrikaStokTakip.Models
{
    public class Kullanici
    {
        public int? KullaniciId { get; set; }
        public string? KullaniciAdi { get; set; } = string.Empty;
        public string? SifreHash { get; set; } = string.Empty;
        public int? BayiId { get; set; }
        public int? RolId { get; set; }
    }
}

