namespace OvrikaStokTakip.Models
{
    public class BarcodeData
    {
        public int Index { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string Timestamp { get; set; } = string.Empty;
        public string SourceIp { get; set; } = string.Empty;
    }
}
