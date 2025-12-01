using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class IrsaliyeRepository : IIrsaliyeRepository
    {
        public async Task<int> IrsaliyeEkleAsync(Irsaliye irsaliye)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO irsaliyeler (irsaliye_no, irsaliye_tipi, bayi_id, irsaliye_tarihi, durum, aciklama, olusturan_kullanici_id, olusturma_tarihi)
                VALUES (@IrsaliyeNo, @IrsaliyeTipi, @BayiId, @IrsaliyeTarihi, @Durum, @Aciklama, @OlusturanKullaniciId, @OlusturmaTarihi)
                RETURNING irsaliye_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeNo", irsaliye.IrsaliyeNo);
            command.Parameters.AddWithValue("@IrsaliyeTipi", irsaliye.IrsaliyeTipi);
            command.Parameters.AddWithValue("@BayiId", irsaliye.BayiId);
            command.Parameters.AddWithValue("@IrsaliyeTarihi", irsaliye.IrsaliyeTarihi);
            command.Parameters.AddWithValue("@Durum", irsaliye.Durum);
            command.Parameters.AddWithValue("@Aciklama", (object?)irsaliye.Aciklama ?? DBNull.Value);
            command.Parameters.AddWithValue("@OlusturanKullaniciId", (object?)irsaliye.OlusturanKullaniciId ?? DBNull.Value);
            command.Parameters.AddWithValue("@OlusturmaTarihi", (object?)irsaliye.OlusturmaTarihi ?? DateTime.Now);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<Irsaliye?> IrsaliyeIdIleGetirAsync(int irsaliyeId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, bayi_id, irsaliye_tarihi, durum, aciklama, 
                       olusturan_kullanici_id, olusturma_tarihi, tamamlanma_tarihi
                FROM irsaliyeler 
                WHERE irsaliye_id = @IrsaliyeId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", irsaliyeId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new Irsaliye
                {
                    IrsaliyeId = reader.GetInt32(0),
                    IrsaliyeNo = reader.GetString(1),
                    IrsaliyeTipi = reader.GetString(2),
                    BayiId = reader.GetInt32(3),
                    IrsaliyeTarihi = reader.GetDateTime(4),
                    Durum = reader.GetString(5),
                    Aciklama = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OlusturanKullaniciId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    OlusturmaTarihi = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    TamamlanmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
                };
            }

            return null;
        }

        public async Task<List<Irsaliye>> TumIrsaliyeleriGetirAsync()
        {
            var irsaliyeler = new List<Irsaliye>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, bayi_id, irsaliye_tarihi, durum, aciklama, 
                       olusturan_kullanici_id, olusturma_tarihi, tamamlanma_tarihi
                FROM irsaliyeler 
                ORDER BY irsaliye_tarihi DESC, irsaliye_no DESC";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                irsaliyeler.Add(new Irsaliye
                {
                    IrsaliyeId = reader.GetInt32(0),
                    IrsaliyeNo = reader.GetString(1),
                    IrsaliyeTipi = reader.GetString(2),
                    BayiId = reader.GetInt32(3),
                    IrsaliyeTarihi = reader.GetDateTime(4),
                    Durum = reader.GetString(5),
                    Aciklama = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OlusturanKullaniciId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    OlusturmaTarihi = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    TamamlanmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
                });
            }

            return irsaliyeler;
        }

        public async Task<List<Irsaliye>> BayiIrsaliyeleriniGetirAsync(int bayiId)
        {
            var irsaliyeler = new List<Irsaliye>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, bayi_id, irsaliye_tarihi, durum, aciklama, 
                       olusturan_kullanici_id, olusturma_tarihi, tamamlanma_tarihi
                FROM irsaliyeler 
                WHERE bayi_id = @BayiId
                ORDER BY irsaliye_tarihi DESC, irsaliye_no DESC";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                irsaliyeler.Add(new Irsaliye
                {
                    IrsaliyeId = reader.GetInt32(0),
                    IrsaliyeNo = reader.GetString(1),
                    IrsaliyeTipi = reader.GetString(2),
                    BayiId = reader.GetInt32(3),
                    IrsaliyeTarihi = reader.GetDateTime(4),
                    Durum = reader.GetString(5),
                    Aciklama = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OlusturanKullaniciId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    OlusturmaTarihi = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    TamamlanmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
                });
            }

            return irsaliyeler;
        }

        public async Task<List<Irsaliye>> IrsaliyeTipiIleGetirAsync(string irsaliyeTipi)
        {
            var irsaliyeler = new List<Irsaliye>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, bayi_id, irsaliye_tarihi, durum, aciklama, 
                       olusturan_kullanici_id, olusturma_tarihi, tamamlanma_tarihi
                FROM irsaliyeler 
                WHERE irsaliye_tipi = @IrsaliyeTipi
                ORDER BY irsaliye_tarihi DESC, irsaliye_no DESC";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeTipi", irsaliyeTipi);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                irsaliyeler.Add(new Irsaliye
                {
                    IrsaliyeId = reader.GetInt32(0),
                    IrsaliyeNo = reader.GetString(1),
                    IrsaliyeTipi = reader.GetString(2),
                    BayiId = reader.GetInt32(3),
                    IrsaliyeTarihi = reader.GetDateTime(4),
                    Durum = reader.GetString(5),
                    Aciklama = reader.IsDBNull(6) ? null : reader.GetString(6),
                    OlusturanKullaniciId = reader.IsDBNull(7) ? null : reader.GetInt32(7),
                    OlusturmaTarihi = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
                    TamamlanmaTarihi = reader.IsDBNull(9) ? null : reader.GetDateTime(9)
                });
            }

            return irsaliyeler;
        }

        public async Task<bool> IrsaliyeGuncelleAsync(Irsaliye irsaliye)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE irsaliyeler 
                SET irsaliye_no = @IrsaliyeNo, irsaliye_tipi = @IrsaliyeTipi, bayi_id = @BayiId, 
                    irsaliye_tarihi = @IrsaliyeTarihi, durum = @Durum, aciklama = @Aciklama
                WHERE irsaliye_id = @IrsaliyeId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", irsaliye.IrsaliyeId);
            command.Parameters.AddWithValue("@IrsaliyeNo", irsaliye.IrsaliyeNo);
            command.Parameters.AddWithValue("@IrsaliyeTipi", irsaliye.IrsaliyeTipi);
            command.Parameters.AddWithValue("@BayiId", irsaliye.BayiId);
            command.Parameters.AddWithValue("@IrsaliyeTarihi", irsaliye.IrsaliyeTarihi);
            command.Parameters.AddWithValue("@Durum", irsaliye.Durum);
            command.Parameters.AddWithValue("@Aciklama", (object?)irsaliye.Aciklama ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> IrsaliyeTamamlaAsync(int irsaliyeId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE irsaliyeler 
                SET durum = 'TAMAMLANDI', tamamlanma_tarihi = CURRENT_TIMESTAMP
                WHERE irsaliye_id = @IrsaliyeId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", irsaliyeId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<int> IrsaliyeDetayEkleAsync(IrsaliyeDetay detay)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO irsaliye_detaylari (irsaliye_id, stok_karti_id, miktar, siparis_numarasi, bildirim_no, sap_belge_no, aciklama)
                VALUES (@IrsaliyeId, @StokKartiId, @Miktar, @SiparisNumarasi, @BildirimNo, @SapBelgeNo, @Aciklama)
                RETURNING irsaliye_detay_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeId", detay.IrsaliyeId);
            command.Parameters.AddWithValue("@StokKartiId", detay.StokKartiId);
            command.Parameters.AddWithValue("@Miktar", detay.Miktar);
            command.Parameters.AddWithValue("@SiparisNumarasi", (object?)detay.SiparisNumarasi ?? DBNull.Value);
            command.Parameters.AddWithValue("@BildirimNo", (object?)detay.BildirimNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@SapBelgeNo", (object?)detay.SapBelgeNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@Aciklama", (object?)detay.Aciklama ?? DBNull.Value);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<List<IrsaliyeDetay>> IrsaliyeDetaylariniGetirAsync(int irsaliyeId)
        {
            var detaylar = new List<IrsaliyeDetay>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT id.irsaliye_detay_id, id.irsaliye_id, id.stok_karti_id, id.miktar, 
                       id.siparis_numarasi, id.bildirim_no, id.sap_belge_no, id.aciklama,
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
                detaylar.Add(new IrsaliyeDetay
                {
                    IrsaliyeDetayId = reader.GetInt32(0),
                    IrsaliyeId = reader.GetInt32(1),
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    SiparisNumarasi = reader.IsDBNull(4) ? null : reader.GetString(4),
                    BildirimNo = reader.IsDBNull(5) ? null : reader.GetString(5),
                    SapBelgeNo = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Aciklama = reader.IsDBNull(7) ? null : reader.GetString(7),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(2),
                        StokKodu = reader.GetString(8),
                        StokAdi = reader.GetString(9),
                        UrunKodu = reader.IsDBNull(10) ? null : reader.GetString(10),
                        Barkod = reader.IsDBNull(11) ? null : reader.GetString(11)
                    }
                });
            }

            return detaylar;
        }

        public async Task<bool> IrsaliyeDetaySilAsync(int irsaliyeDetayId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = "DELETE FROM irsaliye_detaylari WHERE irsaliye_detay_id = @IrsaliyeDetayId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeDetayId", irsaliyeDetayId);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<string> SonrakiIrsaliyeNoGetirAsync(string irsaliyeTipi)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT COALESCE(MAX(CAST(irsaliye_no AS INTEGER)), 0) + 1
                FROM irsaliyeler 
                WHERE irsaliye_tipi = @IrsaliyeTipi
                AND irsaliye_no ~ '^[0-9]+$'";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@IrsaliyeTipi", irsaliyeTipi);

            try
            {
                var result = await command.ExecuteScalarAsync();
                var nextNumber = result != null ? Convert.ToInt32(result) : 1;
                return nextNumber.ToString();
            }
            catch (Exception)
            {
                return "1";
            }
        }
    }
}
