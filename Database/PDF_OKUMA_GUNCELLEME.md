# PDF Okuma Güncelleme Notları

## Yapılan Değişiklikler

### 1. **PdfPig Kütüphanesi Eklendi**
- **Eski**: PdfSharp'ın content reader metodları (güvenilir değildi)
- **Yeni**: UglyToad.PdfPig (MIT lisanslı, açık kaynak, çok daha güvenilir)
- **Paket**: `PdfPig` versiyon 0.1.9

### 2. **PDF Metin Çıkarma İyileştirildi**
```csharp
// Eski yöntem - PdfSharp ContentReader (karmaşık ve sorunlu)
var content = ContentReader.ReadContent(page);
ExtractTextFromContent(content, textBuilder);

// Yeni yöntem - PdfPig (basit ve güvenilir)
using (var document = UglyToad.PdfPig.PdfDocument.Open(pdfDosyaYolu))
{
    foreach (var page in document.GetPages())
    {
        var sayfaMetni = page.Text; // Direkt metin alınır
        tumMetin.AppendLine(sayfaMetni);
    }
}
```

### 3. **Satır Parse İyileştirmesi**
`SatirdanDepoDetayCikar` metodu PDF formatına göre optimize edildi:

**Format**: `Sıra No | Malzeme Kodu | Malzeme Numarası | Malzeme Tanımı | Miktar | Birim | Sipariş No | Bildirim No | SAP Belge No`

**Örnek**:
```
000010 55555000003061 13108236 VARENA KONSOL-ŞİFONYER AYNASI 1 Adet 1104511982 9400098718
```

**Parsing Kuralları**:
- Sıra No: 6 haneli sayı (`^\d{6}$`)
- Malzeme Kodu: 14 haneli sayı (`^\d{14}$`)
- Malzeme Numarası: 8 haneli sayı (`^\d{8}$`) - Barkod olarak da kullanılır
- Malzeme Tanımı: Sayısal değere veya "Adet" kelimesine kadar tüm kelimeler
- Miktar: 1-3 haneli sayı (`^\d{1,3}$`)
- Birim: "Adet", "Kutu", "Koli", "Paket" gibi kelimeler
- Sipariş Numarası: 10 haneli sayı (`^\d{10}$`)
- Bildirim No: 10 haneli sayı (`^\d{10}$`)
- SAP Belge No: Kalan tüm değerler

### 4. **Avantajlar**
✅ **Daha Güvenilir**: PdfPig endüstride kanıtlanmış bir kütüphane
✅ **Daha Basit Kod**: ContentReader karmaşıklığı kaldırıldı
✅ **Daha İyi Performans**: Direkt metin okuma, parse işlemi yok
✅ **Unicode Desteği**: Türkçe karakterler doğru okunur
✅ **Tablo Desteği**: Tablo formatındaki PDF'ler daha iyi parse edilir

### 5. **Test Önerileri**
1. Örnek PDF'i (`YIR2025001133895.pdf`) yükleyin
2. Gelen İrsaliye penceresinde "PDF Yükle" butonuna tıklayın
3. Ürünlerin doğru şekilde listelendiğini kontrol edin
4. Stok kodları, miktarlar ve sipariş numaralarının doğru olduğunu doğrulayın

### 6. **Veritabanı Güncellemesi**
`Database/update_irsaliye_detaylari.sql` scriptini çalıştırın:
```sql
-- Yeni alanlar
ALTER TABLE irsaliye_detaylari ADD COLUMN IF NOT EXISTS siparis_numarasi VARCHAR(50);
ALTER TABLE irsaliye_detaylari ADD COLUMN IF NOT EXISTS bildirim_no VARCHAR(50);
ALTER TABLE irsaliye_detaylari ADD COLUMN IF NOT EXISTS sap_belge_no VARCHAR(50);
```

## Kullanım

1. **Veritabanını Güncelleyin**: `update_irsaliye_detaylari.sql` scriptini çalıştırın
2. **Projeyi Derleyin**: `dotnet build`
3. **Uygulamayı Çalıştırın**
4. **PDF Yükleyin**: Gelen İrsaliye penceresinden PDF yükleyin
5. **Kontrol Edin**: Ürünlerin doğru parse edildiğini doğrulayın

## Sorun Giderme

### PDF Okunamıyor Hatası
- PDF dosyasının bozuk olmadığından emin olun
- PDF'in şifreli olmadığını kontrol edin
- PDF'in metin içerdiğinden emin olun (görsel PDF değil)

### Ürünler Eşleşmiyor
- Stok kartlarının malzeme kodlarının veritabanında olduğunu kontrol edin
- Barkod veya ürün kodu eşleştirmelerini kontrol edin
- Gerekirse manuel düzeltme yapın

### Satır Parse Hatası
- PDF formatının örnekteki gibi olduğunu kontrol edin
- Debug modda `SatirdanDepoDetayCikar` metodunu izleyin
- Regex pattern'leri gerekirse ayarlayın

## Geliştirme Notları

- **PdfPig GitHub**: https://github.com/UglyToad/PdfPig
- **Lisans**: MIT (ticari kullanım için uygundur)
- **Dokümantasyon**: Kendi PDF formatınız için parse kurallarını özelleştirin

