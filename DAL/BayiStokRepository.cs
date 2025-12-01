using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class BayiStokRepository : IBayiStokRepository
    {
        public async Task<List<BayiStok>> BayiStoklariniGetirAsync(int bayiId)
        {
            var bayiStoklar = new List<BayiStok>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT bs.bayi_stok_id, bs.bayi_id, bs.stok_karti_id, bs.miktar, bs.son_guncelleme_tarihi,
                       sk.stok_kodu, sk.stok_adi, sk.barkod
                FROM bayi_stok bs
                INNER JOIN stok_kartlari sk ON bs.stok_karti_id = sk.stok_karti_id
                WHERE bs.bayi_id = @BayiId
                ORDER BY sk.stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                bayiStoklar.Add(new BayiStok
                {
                    BayiStokId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    SonGuncellemeTarihi = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(2),
                        StokKodu = reader.GetString(5),
                        StokAdi = reader.GetString(6),
                        Barkod = reader.IsDBNull(7) ? null : reader.GetString(7)
                    }
                });
            }

            return bayiStoklar;
        }

        public async Task<BayiStok?> BayiStokGetirAsync(int bayiId, int stokKartiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT bayi_stok_id, bayi_id, stok_karti_id, miktar, son_guncelleme_tarihi
                FROM bayi_stok
                WHERE bayi_id = @BayiId AND stok_karti_id = @StokKartiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new BayiStok
                {
                    BayiStokId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    SonGuncellemeTarihi = reader.IsDBNull(4) ? null : reader.GetDateTime(4)
                };
            }

            return null;
        }

        public async Task<bool> BayiStokGuncelleAsync(int bayiId, int stokKartiId, int miktar)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // Önce kayıt var mı kontrol et
            var mevcutStok = await BayiStokGetirAsync(bayiId, stokKartiId);
            
            if (mevcutStok == null)
            {
                // Yeni kayıt oluştur
                const string insertQuery = @"
                    INSERT INTO bayi_stok (bayi_id, stok_karti_id, miktar, son_guncelleme_tarihi)
                    VALUES (@BayiId, @StokKartiId, @Miktar, CURRENT_TIMESTAMP)
                    ON CONFLICT (bayi_id, stok_karti_id) 
                    DO UPDATE SET miktar = @Miktar, son_guncelleme_tarihi = CURRENT_TIMESTAMP";

                using var insertCommand = new NpgsqlCommand(insertQuery, connection);
                insertCommand.Parameters.AddWithValue("@BayiId", bayiId);
                insertCommand.Parameters.AddWithValue("@StokKartiId", stokKartiId);
                insertCommand.Parameters.AddWithValue("@Miktar", miktar);

                var affectedRows = await insertCommand.ExecuteNonQueryAsync();
                return affectedRows > 0;
            }
            else
            {
                // Mevcut kaydı güncelle
                const string updateQuery = @"
                    UPDATE bayi_stok 
                    SET miktar = @Miktar, son_guncelleme_tarihi = CURRENT_TIMESTAMP
                    WHERE bayi_id = @BayiId AND stok_karti_id = @StokKartiId";

                using var updateCommand = new NpgsqlCommand(updateQuery, connection);
                updateCommand.Parameters.AddWithValue("@BayiId", bayiId);
                updateCommand.Parameters.AddWithValue("@StokKartiId", stokKartiId);
                updateCommand.Parameters.AddWithValue("@Miktar", miktar);

                var affectedRows = await updateCommand.ExecuteNonQueryAsync();
                return affectedRows > 0;
            }
        }

        public async Task<bool> BayiStokArtirAsync(int bayiId, int stokKartiId, int miktar)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO bayi_stok (bayi_id, stok_karti_id, miktar, son_guncelleme_tarihi)
                VALUES (@BayiId, @StokKartiId, @Miktar, CURRENT_TIMESTAMP)
                ON CONFLICT (bayi_id, stok_karti_id) 
                DO UPDATE SET miktar = bayi_stok.miktar + @Miktar, son_guncelleme_tarihi = CURRENT_TIMESTAMP";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@Miktar", miktar);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> BayiStokAzaltAsync(int bayiId, int stokKartiId, int miktar)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE bayi_stok 
                SET miktar = GREATEST(0, miktar - @Miktar), son_guncelleme_tarihi = CURRENT_TIMESTAMP
                WHERE bayi_id = @BayiId AND stok_karti_id = @StokKartiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@Miktar", miktar);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}

