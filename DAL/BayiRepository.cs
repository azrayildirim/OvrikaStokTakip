using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class BayiRepository : IBayiRepository
    {
        public async Task<List<Bayi>> TumBayileriGetirAsync()
        {
            var bayiler = new List<Bayi>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT bayi_id, bayi_adi, adres, telefon, email, olusturma_tarihi 
                FROM bayiler 
                ORDER BY bayi_adi";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                bayiler.Add(new Bayi
                {
                    BayiId = reader.GetInt32(0),
                    BayiAdi = reader.GetString(1),
                    Adres = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Telefon = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Email = reader.IsDBNull(4) ? null : reader.GetString(4),
                    OlusturmaTarihi = reader.IsDBNull(5) ? null : reader.GetDateTime(5)
                });
            }

            return bayiler;
        }

        public async Task<Bayi?> BayiIdIleGetirAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT bayi_id, bayi_adi, adres, telefon, email, olusturma_tarihi 
                FROM bayiler 
                WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Bayi
                {
                    BayiId = reader.GetInt32(0),
                    BayiAdi = reader.GetString(1),
                    Adres = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Telefon = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Email = reader.IsDBNull(4) ? null : reader.GetString(4),
                    OlusturmaTarihi = reader.IsDBNull(5) ? null : reader.GetDateTime(5)
                };
            }

            return null;
        }

        public async Task<int> BayiEkleAsync(Bayi bayi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO bayiler (bayi_adi, adres, telefon, email, olusturma_tarihi)
                VALUES (@BayiAdi, @Adres, @Telefon, @Email, @OlusturmaTarihi)
                RETURNING bayi_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiAdi", bayi.BayiAdi);
            command.Parameters.AddWithValue("@Adres", (object?)bayi.Adres ?? DBNull.Value);
            command.Parameters.AddWithValue("@Telefon", (object?)bayi.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Email", (object?)bayi.Email ?? DBNull.Value);
            command.Parameters.AddWithValue("@OlusturmaTarihi", (object?)bayi.OlusturmaTarihi ?? DateTime.Now);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> BayiGuncelleAsync(Bayi bayi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE bayiler 
                SET bayi_adi = @BayiAdi, adres = @Adres, telefon = @Telefon, email = @Email
                WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayi.BayiId);
            command.Parameters.AddWithValue("@BayiAdi", bayi.BayiAdi);
            command.Parameters.AddWithValue("@Adres", (object?)bayi.Adres ?? DBNull.Value);
            command.Parameters.AddWithValue("@Telefon", (object?)bayi.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Email", (object?)bayi.Email ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> BayiSilAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "DELETE FROM bayiler WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}

