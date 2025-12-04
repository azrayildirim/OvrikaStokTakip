using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class CikisFaturaRepository : ICikisFaturaRepository
    {
        public async Task<int> FaturaEkleAsync(CikisFatura fatura)
        {
            // Çıkış faturaları için cikis_irsaliyeleri tablosu kullanılıyor
            // Bu metod artık kullanılmıyor, çünkü fatura oluşturma işlemi çıkış irsaliyesi oluşturulurken yapılıyor
            throw new NotImplementedException("Çıkış faturaları cikis_irsaliyeleri tablosu üzerinden yönetiliyor.");
        }

        public async Task<bool> FaturaDetayEkleAsync(CikisFaturaDetay detay)
        {
            // Çıkış faturaları için irsaliye_detaylari tablosu kullanılıyor
            // Bu metod artık kullanılmıyor, çünkü detay ekleme işlemi çıkış irsaliyesi oluşturulurken yapılıyor
            throw new NotImplementedException("Çıkış fatura detayları irsaliye_detaylari tablosu üzerinden yönetiliyor.");
        }

        public async Task<CikisFatura?> FaturaIdIleGetirAsync(int faturaId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // cikis_irsaliyeleri tablosundan çıkış irsaliyesini al (fatura olarak gösterilecek)
            const string query = @"
                SELECT ci.irsaliye_id, ci.bayi_id, ci.irsaliye_no, ci.irsaliye_tarihi,
                       b.bayi_adi
                FROM cikis_irsaliyeleri ci
                LEFT JOIN bayiler b ON ci.bayi_id = b.bayi_id
                WHERE ci.irsaliye_id = @IrsaliyeId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", faturaId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new CikisFatura
                {
                    FaturaId = reader.GetInt32(0), // irsaliye_id
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2), // irsaliye_no
                    IrsaliyeNo = reader.GetString(2), // irsaliye_no aynı zamanda fatura no olarak gösteriliyor
                    FaturaTarihi = reader.GetDateTime(3),
                    Bayi = reader.IsDBNull(4) ? null : new Bayi { BayiAdi = reader.GetString(4) }
                };
            }

            return null;
        }

        public async Task<string> YeniFaturaNoOlusturAsync(int bayiId)
        {
            // Bu metod artık kullanılmıyor, çünkü fatura numarası çıkış irsaliyesi numarası olarak kullanılıyor
            // CikisIrsaliyeRepository.SonrakiCikisIrsaliyeNoGetirAsync kullanılmalı
            throw new NotImplementedException("Çıkış fatura numarası çıkış irsaliyesi numarası olarak kullanılıyor.");
        }

        public async Task<List<CikisFatura>> TumFaturalariGetirAsync()
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // cikis_irsaliyeleri tablosundan tüm çıkış irsaliyelerini al (faturalar olarak gösterilecek)
            const string query = @"
                SELECT ci.irsaliye_id, ci.bayi_id, ci.irsaliye_no, ci.irsaliye_tarihi,
                       b.bayi_adi
                FROM cikis_irsaliyeleri ci
                LEFT JOIN bayiler b ON ci.bayi_id = b.bayi_id
                ORDER BY ci.irsaliye_tarihi DESC, ci.irsaliye_id DESC";

            var faturalar = new List<CikisFatura>();

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                faturalar.Add(new CikisFatura
                {
                    FaturaId = reader.GetInt32(0), // irsaliye_id
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2), // irsaliye_no
                    IrsaliyeNo = reader.GetString(2), // irsaliye_no aynı zamanda fatura no olarak gösteriliyor
                    FaturaTarihi = reader.GetDateTime(3),
                    Bayi = reader.IsDBNull(4) ? null : new Bayi { BayiAdi = reader.GetString(4) }
                });
            }

            return faturalar;
        }

        public async Task<List<CikisFatura>> BayiCikisFaturalariniGetirAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // cikis_irsaliyeleri tablosundan belirli bayinin çıkış irsaliyelerini al
            const string query = @"
                SELECT ci.irsaliye_id, ci.bayi_id, ci.irsaliye_no, ci.irsaliye_tarihi,
                       b.bayi_adi
                FROM cikis_irsaliyeleri ci
                LEFT JOIN bayiler b ON ci.bayi_id = b.bayi_id
                WHERE ci.bayi_id = @BayiId
                ORDER BY ci.irsaliye_tarihi DESC, ci.irsaliye_id DESC";

            var faturalar = new List<CikisFatura>();

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                faturalar.Add(new CikisFatura
                {
                    FaturaId = reader.GetInt32(0), // irsaliye_id
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2), // irsaliye_no
                    IrsaliyeNo = reader.GetString(2), // irsaliye_no aynı zamanda fatura no olarak gösteriliyor
                    FaturaTarihi = reader.GetDateTime(3),
                    Bayi = reader.IsDBNull(4) ? null : new Bayi { BayiAdi = reader.GetString(4) }
                });
            }

            return faturalar;
        }

        public async Task<List<CikisFaturaDetay>> FaturaDetaylariniGetirAsync(int faturaId)
        {
            var detaylar = new List<CikisFaturaDetay>();

            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // irsaliye_detaylari tablosundan çıkış irsaliyesi detaylarını al
            const string query = @"
                SELECT id.irsaliye_detay_id, id.irsaliye_id, id.stok_karti_id, id.miktar,
                       sk.stok_kodu, sk.stok_adi, sk.urun_kodu, sk.barkod, sk.ust_urun_stok_kodu
                FROM irsaliye_detaylari id
                INNER JOIN stok_kartlari sk ON id.stok_karti_id = sk.stok_karti_id
                WHERE id.irsaliye_id = @IrsaliyeId
                ORDER BY sk.stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", faturaId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                detaylar.Add(new CikisFaturaDetay
                {
                    FaturaDetayId = reader.GetInt32(0), // irsaliye_detay_id
                    FaturaId = reader.GetInt32(1), // irsaliye_id
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    BirimFiyat = 0, // irsaliye_detaylari tablosunda birim_fiyat yok, varsayılan 0
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(2),
                        StokKodu = reader.GetString(4),
                        StokAdi = reader.GetString(5),
                        UrunKodu = reader.IsDBNull(6) ? null : reader.GetString(6),
                        Barkod = reader.IsDBNull(7) ? null : reader.GetString(7),
                        UstUrunStokKodu = reader.IsDBNull(8) ? null : reader.GetString(8)
                    }
                });
            }

            return detaylar;
        }
    }
}

