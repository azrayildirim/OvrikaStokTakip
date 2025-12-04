using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class BayiStokRepository : IBayiStokRepository
    {
        /// <summary>
        /// Belirli bir bayinin stoklarını, stok_hareketleri tablosundaki giriş/çıkışların net toplamına göre hesaplar.
        /// </summary>
        public async Task<List<BayiStok>> BayiStoklariniGetirAsync(int bayiId)
        {
            var bayiStoklar = new List<BayiStok>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT 
                    h.bayi_id,
                    h.stok_karti_id,
                    SUM(CASE WHEN h.hareket_tipi = 1 THEN h.miktar ELSE -h.miktar END) AS miktar,
                    MAX(h.hareket_tarihi) AS son_hareket_tarihi,
                    sk.stok_kodu,
                    sk.stok_adi,
                    sk.barkod,
                    sk.ust_urun_stok_kodu
                FROM stok_hareketleri h
                INNER JOIN stok_kartlari sk ON h.stok_karti_id = sk.stok_karti_id
                WHERE h.bayi_id = @BayiId
                GROUP BY h.bayi_id, h.stok_karti_id, sk.stok_kodu, sk.stok_adi, sk.barkod, sk.ust_urun_stok_kodu
                HAVING SUM(CASE WHEN h.hareket_tipi = 1 THEN h.miktar ELSE -h.miktar END) > 0
                ORDER BY sk.stok_adi;";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var miktar = reader.GetInt32(2);
                if (miktar <= 0)
                    continue;

                bayiStoklar.Add(new BayiStok
                {
                    BayiStokId = 0, // Artık fiziksel ID yok, hesaplanmış stok
                    BayiId = reader.GetInt32(0),
                    StokKartiId = reader.GetInt32(1),
                    Miktar = miktar,
                    SonGuncellemeTarihi = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(1),
                        StokKodu = reader.GetString(4),
                        StokAdi = reader.GetString(5),
                        Barkod = reader.IsDBNull(6) ? null : reader.GetString(6),
                        UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7)
                    }
                });
            }

            return bayiStoklar;
        }

        /// <summary>
        /// Tüm bayilerin stoklarını, stok_hareketleri üzerinden hesaplar.
        /// </summary>
        public async Task<List<BayiStok>> TumBayiStoklariniGetirAsync()
        {
            var bayiStoklar = new List<BayiStok>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT 
                    h.bayi_id,
                    h.stok_karti_id,
                    SUM(CASE WHEN h.hareket_tipi = 1 THEN h.miktar ELSE -h.miktar END) AS miktar,
                    MAX(h.hareket_tarihi) AS son_hareket_tarihi,
                    sk.stok_kodu,
                    sk.stok_adi,
                    sk.barkod,
                    b.bayi_adi
                FROM stok_hareketleri h
                INNER JOIN stok_kartlari sk ON h.stok_karti_id = sk.stok_karti_id
                INNER JOIN bayiler b ON h.bayi_id = b.bayi_id
                GROUP BY h.bayi_id, h.stok_karti_id, sk.stok_kodu, sk.stok_adi, sk.barkod, b.bayi_adi
                HAVING SUM(CASE WHEN h.hareket_tipi = 1 THEN h.miktar ELSE -h.miktar END) > 0
                ORDER BY b.bayi_adi, sk.stok_adi;";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var miktar = reader.GetInt32(2);
                if (miktar <= 0)
                    continue;

                bayiStoklar.Add(new BayiStok
                {
                    BayiStokId = 0,
                    BayiId = reader.GetInt32(0),
                    StokKartiId = reader.GetInt32(1),
                    Miktar = miktar,
                    SonGuncellemeTarihi = reader.IsDBNull(3) ? null : reader.GetDateTime(3),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(1),
                        StokKodu = reader.GetString(4),
                        StokAdi = reader.GetString(5),
                        Barkod = reader.IsDBNull(6) ? null : reader.GetString(6)
                    },
                    BayiAdi = reader.IsDBNull(7) ? null : reader.GetString(7)
                });
            }

            return bayiStoklar;
        }

        /// <summary>
        /// Tek bir stok kartı için ilgili bayinin güncel stok miktarını döner.
        /// </summary>
        public async Task<BayiStok?> BayiStokGetirAsync(int bayiId, int stokKartiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT 
                    bayi_id,
                    stok_karti_id,
                    SUM(CASE WHEN hareket_tipi = 1 THEN miktar ELSE -miktar END) AS miktar,
                    MAX(hareket_tarihi) AS son_hareket_tarihi
                FROM stok_hareketleri
                WHERE bayi_id = @BayiId AND stok_karti_id = @StokKartiId
                GROUP BY bayi_id, stok_karti_id;";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                var miktar = reader.GetInt32(2);
                return new BayiStok
                {
                    BayiStokId = 0,
                    BayiId = reader.GetInt32(0),
                    StokKartiId = reader.GetInt32(1),
                    Miktar = miktar,
                    SonGuncellemeTarihi = reader.IsDBNull(3) ? null : reader.GetDateTime(3)
                };
            }

            return null;
        }

        /// <summary>
        /// Artık bayi_stok tablosu olmadığı için, verilen hedef miktara göre düzeltici hareket ekler.
        /// Kullanımda değil, geriye dönük uyumluluk için bırakıldı.
        /// </summary>
        public async Task<bool> BayiStokGuncelleAsync(int bayiId, int stokKartiId, int miktar)
        {
            var mevcut = await BayiStokGetirAsync(bayiId, stokKartiId);
            var mevcutMiktar = mevcut?.Miktar ?? 0;

            var fark = miktar - mevcutMiktar;
            if (fark == 0)
                return true;

            if (fark > 0)
            {
                return await BayiStokArtirAsync(bayiId, stokKartiId, fark);
            }
            else
            {
                return await BayiStokAzaltAsync(bayiId, stokKartiId, -fark);
            }
        }

        /// <summary>
        /// Belirtilen miktar kadar GİRİŞ hareketi ekler.
        /// </summary>
        public async Task<bool> BayiStokArtirAsync(int bayiId, int stokKartiId, int miktar, int? referansBelgeId = null, string? referansBelgeTipi = null)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO stok_hareketleri (bayi_id, stok_karti_id, hareket_tarihi, hareket_tipi, miktar, referans_belge_id, referans_belge_tipi)
                VALUES (@BayiId, @StokKartiId, CURRENT_TIMESTAMP, 1, @Miktar, @ReferansBelgeId, @ReferansBelgeTipi);";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@Miktar", miktar);
            command.Parameters.AddWithValue("@ReferansBelgeId", (object?)referansBelgeId ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReferansBelgeTipi", (object?)referansBelgeTipi ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        /// <summary>
        /// Belirtilen miktar kadar ÇIKIŞ hareketi ekler.
        /// </summary>
        public async Task<bool> BayiStokAzaltAsync(int bayiId, int stokKartiId, int miktar, int? referansBelgeId = null, string? referansBelgeTipi = null)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO stok_hareketleri (bayi_id, stok_karti_id, hareket_tarihi, hareket_tipi, miktar, referans_belge_id, referans_belge_tipi)
                VALUES (@BayiId, @StokKartiId, CURRENT_TIMESTAMP, 2, @Miktar, @ReferansBelgeId, @ReferansBelgeTipi);";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@Miktar", miktar);
            command.Parameters.AddWithValue("@ReferansBelgeId", (object?)referansBelgeId ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReferansBelgeTipi", (object?)referansBelgeTipi ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }
    }
}

