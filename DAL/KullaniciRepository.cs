using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class KullaniciRepository : IKullaniciRepository
    {
        public async Task<Kullanici?> KullaniciAdiIleGetirAsync(string kullaniciAdi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT kullanici_id, kullanici_adi, sifre_hash, bayi_id, rol_id 
                FROM kullanicilar 
                WHERE kullanici_adi = @KullaniciAdi";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciAdi", kullaniciAdi);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Kullanici
                {
                    KullaniciId = reader.GetInt32(0),
                    KullaniciAdi = reader.GetString(1),
                    SifreHash = reader.GetString(2),
                    BayiId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4)
                };
            }

            return null;
        }

        public async Task<List<Kullanici>> TumKullanicilariGetirAsync()
        {
            var kullanicilar = new List<Kullanici>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT kullanici_id, kullanici_adi, sifre_hash, bayi_id, rol_id 
                FROM kullanicilar 
                WHERE kullanici_adi != 'ovrika'
                ORDER BY kullanici_adi";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                kullanicilar.Add(new Kullanici
                {
                    KullaniciId = reader.GetInt32(0),
                    KullaniciAdi = reader.GetString(1),
                    SifreHash = reader.GetString(2),
                    BayiId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4)
                });
            }

            return kullanicilar;
        }

        public async Task<Kullanici?> KullaniciIdIleGetirAsync(int kullaniciId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT kullanici_id, kullanici_adi, sifre_hash, bayi_id, rol_id 
                FROM kullanicilar 
                WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullaniciId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Kullanici
                {
                    KullaniciId = reader.GetInt32(0),
                    KullaniciAdi = reader.GetString(1),
                    SifreHash = reader.GetString(2),
                    BayiId = reader.IsDBNull(3) ? null : reader.GetInt32(3),
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4)
                };
            }

            return null;
        }

        public async Task<int> KullaniciEkleAsync(Kullanici kullanici)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO kullanicilar (kullanici_adi, sifre_hash, bayi_id, rol_id )
                VALUES (@KullaniciAdi, @SifreHash, @BayiId, @RolId)
                RETURNING kullanici_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciAdi", kullanici.KullaniciAdi);
            command.Parameters.AddWithValue("@SifreHash", kullanici.SifreHash);
            command.Parameters.AddWithValue("@BayiId", (object?)kullanici.BayiId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RolId", (object?)kullanici.RolId ?? DBNull.Value);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> KullaniciGuncelleAsync(Kullanici kullanici)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE kullanicilar 
                SET kullanici_adi = @KullaniciAdi, sifre_hash = @SifreHash, bayi_id = @BayiId, rol_id = @RolId
                WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullanici.KullaniciId);
            command.Parameters.AddWithValue("@KullaniciAdi", kullanici.KullaniciAdi);
            command.Parameters.AddWithValue("@SifreHash", kullanici.SifreHash);
            command.Parameters.AddWithValue("@BayiId", (object?)kullanici.BayiId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RolId", (object?)kullanici.RolId ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> KullaniciSilAsync(int kullaniciId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "DELETE FROM kullanicilar WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullaniciId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}

