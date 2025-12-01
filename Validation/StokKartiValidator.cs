using System.Text.RegularExpressions;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Validation
{
    /// <summary>
    /// Validator for StokKarti model
    /// </summary>
    public class StokKartiValidator : IStokKartiValidator
    {
        public (bool IsValid, List<string> Errors) Validate(StokKarti stokKarti)
        {
            var errors = new List<string>();

            if (stokKarti == null)
            {
                errors.Add("Stok kartı null olamaz.");
                return (false, errors);
            }

            // StokKodu validasyonu
            if (string.IsNullOrWhiteSpace(stokKarti.StokKodu))
            {
                errors.Add("Stok kodu boş olamaz.");
            }
            else if (stokKarti.StokKodu.Length > 100)
            {
                errors.Add("Stok kodu 100 karakterden uzun olamaz.");
            }

            // StokAdi validasyonu
            if (string.IsNullOrWhiteSpace(stokKarti.StokAdi))
            {
                errors.Add("Stok adı boş olamaz.");
            }
            else if (stokKarti.StokAdi.Length > 255)
            {
                errors.Add("Stok adı 255 karakterden uzun olamaz.");
            }

            // Barkod validasyonu (opsiyonel ama dolu ise format kontrolü)
            if (!string.IsNullOrWhiteSpace(stokKarti.Barkod))
            {
                if (stokKarti.Barkod.Length > 100)
                {
                    errors.Add("Barkod 100 karakterden uzun olamaz.");
                }

                // Basit barkod format kontrolü (sadece alfanumerik ve bazı özel karakterler)
                if (!Regex.IsMatch(stokKarti.Barkod, @"^[A-Za-z0-9\-_]+$"))
                {
                    errors.Add("Barkod formatı geçersiz. Sadece harf, rakam, tire (-) ve alt çizgi (_) kullanılabilir.");
                }
            }

            // StokMiktari validasyonu
            if (stokKarti.StokMiktari < 0)
            {
                errors.Add("Stok miktarı negatif olamaz.");
            }

            // GerekliAdet validasyonu
            if (stokKarti.GerekliAdet < 0)
            {
                errors.Add("Gerekli adet negatif olamaz.");
            }

            // GerekliAdet mantık kontrolü (eğer alt ürün ise gerekli adet > 0 olmalı)
            if (!string.IsNullOrWhiteSpace(stokKarti.UstUrunStokKodu) && stokKarti.GerekliAdet <= 0)
            {
                errors.Add("Alt ürün için gerekli adet 0'dan büyük olmalıdır.");
            }

            return (errors.Count == 0, errors);
        }
    }
}

