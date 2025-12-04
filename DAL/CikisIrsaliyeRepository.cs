using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class CikisIrsaliyeRepository : ICikisIrsaliyeRepository
    {
        public async Task<int> CikisIrsaliyeEkleAsync(CikisIrsaliye irsaliye)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO cikis_irsaliyeleri (bayi_id, irsaliye_no, irsaliye_tarihi)
                VALUES (@BayiId, @IrsaliyeNo, @IrsaliyeTarihi)
                RETURNING irsaliye_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", irsaliye.BayiId);
            command.Parameters.AddWithValue("@IrsaliyeNo", irsaliye.IrsaliyeNo);
            command.Parameters.AddWithValue("@IrsaliyeTarihi", irsaliye.IrsaliyeTarihi);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<CikisIrsaliye?> CikisIrsaliyeIdIleGetirAsync(int irsaliyeId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT irsaliye_id, bayi_id, irsaliye_no, irsaliye_tarihi
                FROM cikis_irsaliyeleri
                WHERE irsaliye_id = @IrsaliyeId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", irsaliyeId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new CikisIrsaliye
                {
                    IrsaliyeId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    IrsaliyeNo = reader.GetString(2),
                    IrsaliyeTarihi = reader.GetDateTime(3)
                };
            }

            return null;
        }

        public async Task<int> CikisIrsaliyeDetayEkleAsync(CikisIrsaliyeDetay detay)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO irsaliye_detaylari (irsaliye_id, stok_karti_id, miktar)
                VALUES (@IrsaliyeId, @StokKartiId, @Miktar)
                RETURNING irsaliye_detay_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", detay.IrsaliyeId);
            command.Parameters.AddWithValue("@StokKartiId", detay.StokKartiId);
            command.Parameters.AddWithValue("@Miktar", detay.Miktar);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<List<CikisIrsaliyeDetay>> CikisIrsaliyeDetaylariniGetirAsync(int irsaliyeId)
        {
            var detaylar = new List<CikisIrsaliyeDetay>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT id.irsaliye_detay_id, id.irsaliye_id, id.stok_karti_id, id.miktar,
                       sk.stok_kodu, sk.stok_adi, sk.urun_kodu, sk.barkod
                FROM irsaliye_detaylari id
                INNER JOIN stok_kartlari sk ON id.stok_karti_id = sk.stok_karti_id
                WHERE id.irsaliye_id = @IrsaliyeId
                ORDER BY sk.stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", irsaliyeId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                detaylar.Add(new CikisIrsaliyeDetay
                {
                    IrsaliyeDetayId = reader.GetInt32(0),
                    IrsaliyeId = reader.GetInt32(1),
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(2),
                        StokKodu = reader.GetString(4),
                        StokAdi = reader.GetString(5),
                        UrunKodu = reader.IsDBNull(6) ? null : reader.GetString(6),
                        Barkod = reader.IsDBNull(7) ? null : reader.GetString(7)
                    }
                });
            }

            return detaylar;
        }

        public async Task<string> SonrakiCikisIrsaliyeNoGetirAsync()
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT COALESCE(MAX(CAST(SUBSTRING(irsaliye_no FROM '[0-9]+') AS INTEGER)), 0) + 1
                FROM cikis_irsaliyeleri
                WHERE irsaliye_no ~ '^CI-[0-9]+$'";

            using var command = new NpgsqlCommand(query, connection);
            var result = await command.ExecuteScalarAsync();
            var siraNo = Convert.ToInt32(result ?? 1);

            return $"CI-{siraNo:D6}";
        }
    }
}



