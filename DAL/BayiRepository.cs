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
                SELECT bayi_id, bayi_adi, telefon, fax, email, web_sitesi, adres, 
                       vergi_no, vergi_dairesi, mernis_no, ticaret_sicil_no, aktif, olusturma_tarihi 
                FROM bayiler 
                ORDER BY aktif DESC, bayi_adi";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                bayiler.Add(new Bayi
                {
                    BayiId = reader.GetInt32(0),
                    BayiAdi = reader.GetString(1),
                    Telefon = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Fax = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Email = reader.IsDBNull(4) ? null : reader.GetString(4),
                    WebSitesi = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Adres = reader.IsDBNull(6) ? null : reader.GetString(6),
                    VergiNo = reader.IsDBNull(7) ? null : reader.GetString(7),
                    VergiDairesi = reader.IsDBNull(8) ? null : reader.GetString(8),
                    MernisNo = reader.IsDBNull(9) ? null : reader.GetString(9),
                    TicaretSicilNo = reader.IsDBNull(10) ? null : reader.GetString(10),
                    Aktif = reader.IsDBNull(11) ? true : reader.GetBoolean(11),
                    OlusturmaTarihi = reader.IsDBNull(12) ? null : reader.GetDateTime(12)
                });
            }

            return bayiler;
        }

        public async Task<Bayi?> BayiIdIleGetirAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT bayi_id, bayi_adi, telefon, fax, email, web_sitesi, adres, 
                       vergi_no, vergi_dairesi, mernis_no, ticaret_sicil_no, aktif, olusturma_tarihi 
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
                    Telefon = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Fax = reader.IsDBNull(3) ? null : reader.GetString(3),
                    Email = reader.IsDBNull(4) ? null : reader.GetString(4),
                    WebSitesi = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Adres = reader.IsDBNull(6) ? null : reader.GetString(6),
                    VergiNo = reader.IsDBNull(7) ? null : reader.GetString(7),
                    VergiDairesi = reader.IsDBNull(8) ? null : reader.GetString(8),
                    MernisNo = reader.IsDBNull(9) ? null : reader.GetString(9),
                    TicaretSicilNo = reader.IsDBNull(10) ? null : reader.GetString(10),
                    Aktif = reader.IsDBNull(11) ? true : reader.GetBoolean(11),
                    OlusturmaTarihi = reader.IsDBNull(12) ? null : reader.GetDateTime(12)
                };
            }

            return null;
        }

        public async Task<int> BayiEkleAsync(Bayi bayi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO bayiler (bayi_adi, telefon, fax, email, web_sitesi, adres, 
                                    vergi_no, vergi_dairesi, mernis_no, ticaret_sicil_no, aktif, olusturma_tarihi)
                VALUES (@BayiAdi, @Telefon, @Fax, @Email, @WebSitesi, @Adres, 
                        @VergiNo, @VergiDairesi, @MernisNo, @TicaretSicilNo, @Aktif, @OlusturmaTarihi)
                RETURNING bayi_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiAdi", bayi.BayiAdi);
            command.Parameters.AddWithValue("@Telefon", (object?)bayi.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Fax", (object?)bayi.Fax ?? DBNull.Value);
            command.Parameters.AddWithValue("@Email", (object?)bayi.Email ?? DBNull.Value);
            command.Parameters.AddWithValue("@WebSitesi", (object?)bayi.WebSitesi ?? DBNull.Value);
            command.Parameters.AddWithValue("@Adres", (object?)bayi.Adres ?? DBNull.Value);
            command.Parameters.AddWithValue("@VergiNo", (object?)bayi.VergiNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@VergiDairesi", (object?)bayi.VergiDairesi ?? DBNull.Value);
            command.Parameters.AddWithValue("@MernisNo", (object?)bayi.MernisNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@TicaretSicilNo", (object?)bayi.TicaretSicilNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@Aktif", true);
            command.Parameters.AddWithValue("@OlusturmaTarihi", DateTime.Now);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> BayiGuncelleAsync(Bayi bayi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE bayiler 
                SET bayi_adi = @BayiAdi, telefon = @Telefon, fax = @Fax, email = @Email, 
                    web_sitesi = @WebSitesi, adres = @Adres, vergi_no = @VergiNo, 
                    vergi_dairesi = @VergiDairesi, mernis_no = @MernisNo, ticaret_sicil_no = @TicaretSicilNo
                WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayi.BayiId);
            command.Parameters.AddWithValue("@BayiAdi", bayi.BayiAdi);
            command.Parameters.AddWithValue("@Telefon", (object?)bayi.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Fax", (object?)bayi.Fax ?? DBNull.Value);
            command.Parameters.AddWithValue("@Email", (object?)bayi.Email ?? DBNull.Value);
            command.Parameters.AddWithValue("@WebSitesi", (object?)bayi.WebSitesi ?? DBNull.Value);
            command.Parameters.AddWithValue("@Adres", (object?)bayi.Adres ?? DBNull.Value);
            command.Parameters.AddWithValue("@VergiNo", (object?)bayi.VergiNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@VergiDairesi", (object?)bayi.VergiDairesi ?? DBNull.Value);
            command.Parameters.AddWithValue("@MernisNo", (object?)bayi.MernisNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@TicaretSicilNo", (object?)bayi.TicaretSicilNo ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        // Soft delete - bayiyi silmek yerine pasif yapar
        public async Task<bool> BayiSilAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "UPDATE bayiler SET aktif = false WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        // Bayi tekrar aktif etme
        public async Task<bool> BayiAktifEtAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "UPDATE bayiler SET aktif = true WHERE bayi_id = @BayiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}
