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
                SELECT kullanici_id, kullanici_adi, sifre_hash, bayi_id, rol_id,
                       ad_soyad, telefon, eposta, olusturulma_tarihi, son_login_tarih_saat, aktif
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
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    AdSoyad = reader.IsDBNull(5) ? null : reader.GetString(5),
                    Telefon = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Eposta = reader.IsDBNull(7) ? null : reader.GetString(7),
                    OlusturulmaTarihi = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    SonLoginTarihSaat = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                    Aktif = reader.IsDBNull(10) ? true : reader.GetBoolean(10)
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
                SELECT k.kullanici_id, k.kullanici_adi, k.sifre_hash, k.bayi_id, k.rol_id, b.bayi_adi,
                       k.ad_soyad, k.telefon, k.eposta, k.olusturulma_tarihi, k.son_login_tarih_saat, k.aktif
                FROM kullanicilar k
                LEFT JOIN bayiler b ON k.bayi_id = b.bayi_id
                WHERE k.kullanici_adi != 'ovrika'
                ORDER BY k.aktif DESC, k.kullanici_adi";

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
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    BayiAdi = reader.IsDBNull(5) ? null : reader.GetString(5),
                    AdSoyad = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Telefon = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Eposta = reader.IsDBNull(8) ? null : reader.GetString(8),
                    OlusturulmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                    SonLoginTarihSaat = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
                    Aktif = reader.IsDBNull(11) ? true : reader.GetBoolean(11)
                });
            }

            return kullanicilar;
        }

        public async Task<Kullanici?> KullaniciIdIleGetirAsync(int kullaniciId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT k.kullanici_id, k.kullanici_adi, k.sifre_hash, k.bayi_id, k.rol_id, b.bayi_adi,
                       k.ad_soyad, k.telefon, k.eposta, k.olusturulma_tarihi, k.son_login_tarih_saat, k.aktif
                FROM kullanicilar k
                LEFT JOIN bayiler b ON k.bayi_id = b.bayi_id
                WHERE k.kullanici_id = @KullaniciId";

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
                    RolId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                    BayiAdi = reader.IsDBNull(5) ? null : reader.GetString(5),
                    AdSoyad = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Telefon = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Eposta = reader.IsDBNull(8) ? null : reader.GetString(8),
                    OlusturulmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
                    SonLoginTarihSaat = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
                    Aktif = reader.IsDBNull(11) ? true : reader.GetBoolean(11)
                };
            }

            return null;
        }

        public async Task<int> KullaniciEkleAsync(Kullanici kullanici)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO kullanicilar (kullanici_adi, sifre_hash, bayi_id, rol_id, ad_soyad, telefon, eposta, olusturulma_tarihi, aktif)
                VALUES (@KullaniciAdi, @SifreHash, @BayiId, @RolId, @AdSoyad, @Telefon, @Eposta, @OlusturulmaTarihi, @Aktif)
                RETURNING kullanici_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciAdi", kullanici.KullaniciAdi ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@SifreHash", kullanici.SifreHash ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@BayiId", (object?)kullanici.BayiId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RolId", (object?)kullanici.RolId ?? DBNull.Value);
            command.Parameters.AddWithValue("@AdSoyad", (object?)kullanici.AdSoyad ?? DBNull.Value);
            command.Parameters.AddWithValue("@Telefon", (object?)kullanici.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Eposta", (object?)kullanici.Eposta ?? DBNull.Value);
            command.Parameters.AddWithValue("@OlusturulmaTarihi", DateTime.Now);
            command.Parameters.AddWithValue("@Aktif", true);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> KullaniciGuncelleAsync(Kullanici kullanici)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE kullanicilar 
                SET kullanici_adi = @KullaniciAdi, sifre_hash = @SifreHash, bayi_id = @BayiId, rol_id = @RolId,
                    ad_soyad = @AdSoyad, telefon = @Telefon, eposta = @Eposta
                WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullanici.KullaniciId ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@KullaniciAdi", kullanici.KullaniciAdi ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@SifreHash", kullanici.SifreHash ?? (object)DBNull.Value);
            command.Parameters.AddWithValue("@BayiId", (object?)kullanici.BayiId ?? DBNull.Value);
            command.Parameters.AddWithValue("@RolId", (object?)kullanici.RolId ?? DBNull.Value);
            command.Parameters.AddWithValue("@AdSoyad", (object?)kullanici.AdSoyad ?? DBNull.Value);
            command.Parameters.AddWithValue("@Telefon", (object?)kullanici.Telefon ?? DBNull.Value);
            command.Parameters.AddWithValue("@Eposta", (object?)kullanici.Eposta ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> KullaniciSilAsync(int kullaniciId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // Soft delete - aktif = false yap
            const string query = "UPDATE kullanicilar SET aktif = false WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullaniciId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> KullaniciAktifEtAsync(int kullaniciId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "UPDATE kullanicilar SET aktif = true WHERE kullanici_id = @KullaniciId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@KullaniciId", kullaniciId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}
