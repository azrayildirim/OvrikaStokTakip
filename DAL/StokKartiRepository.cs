using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class StokKartiRepository : IStokKartiRepository
    {
        public async Task<int> StokKartiEkleAsync(StokKarti stokKarti)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO stok_kartlari (stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi)
                VALUES (@StokKodu, @UrunKodu, @Barkod, @StokAdi, @Aciklama, @UrunAile, @UstUrunStokKodu, @GerekliAdet, @BayiId, @OlusturmaTarihi)
                RETURNING stok_karti_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@StokKodu", stokKarti.StokKodu);
            command.Parameters.AddWithValue("@UrunKodu", (object?)stokKarti.UrunKodu ?? DBNull.Value);
            command.Parameters.AddWithValue("@Barkod", (object?)stokKarti.Barkod ?? DBNull.Value);
            command.Parameters.AddWithValue("@StokAdi", stokKarti.StokAdi);
            command.Parameters.AddWithValue("@Aciklama", (object?)stokKarti.Aciklama ?? DBNull.Value);
            command.Parameters.AddWithValue("@UrunAile", (object?)stokKarti.UrunAile ?? DBNull.Value);
            command.Parameters.AddWithValue("@UstUrunStokKodu", (object?)stokKarti.UstUrunStokKodu ?? DBNull.Value);
            command.Parameters.AddWithValue("@GerekliAdet", stokKarti.GerekliAdet);
            command.Parameters.AddWithValue("@BayiId", (object?)stokKarti.BayiId ?? DBNull.Value);
            command.Parameters.AddWithValue("@OlusturmaTarihi", (object?)stokKarti.OlusturmaTarihi ?? DateTime.Now);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<List<StokKarti>> TumStokKartlariniGetirAsync()
        {
            var stokKartlari = new List<StokKarti>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                ORDER BY stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                stokKartlari.Add(new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                });
            }

            return stokKartlari;
        }

        public async Task<StokKarti?> StokKartiIdIleGetirAsync(int stokKartiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                WHERE stok_karti_id = @StokKartiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                };
            }

            return null;
        }

        public async Task<StokKarti?> StokKoduIleGetirAsync(string stokKodu)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                WHERE stok_kodu = @StokKodu";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@StokKodu", stokKodu);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                };
            }

            return null;
        }

        public async Task<StokKarti?> BarkodIleGetirAsync(string barkod)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                WHERE barkod = @Barkod";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@Barkod", barkod);

            using var reader = await command.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                return new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                };
            }

            return null;
        }

        public async Task<bool> StokKartiGuncelleAsync(StokKarti stokKarti)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                UPDATE stok_kartlari 
                SET stok_kodu = @StokKodu, urun_kodu = @UrunKodu, barkod = @Barkod, stok_adi = @StokAdi, 
                    aciklama = @Aciklama, urun_aile = @UrunAile, ust_urun_stok_kodu = @UstUrunStokKodu, gerekli_adet = @GerekliAdet, bayi_id = @BayiId
                WHERE stok_karti_id = @StokKartiId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@StokKartiId", stokKarti.StokKartiId);
            command.Parameters.AddWithValue("@StokKodu", stokKarti.StokKodu);
            command.Parameters.AddWithValue("@UrunKodu", (object?)stokKarti.UrunKodu ?? DBNull.Value);
            command.Parameters.AddWithValue("@Barkod", (object?)stokKarti.Barkod ?? DBNull.Value);
            command.Parameters.AddWithValue("@StokAdi", stokKarti.StokAdi);
            command.Parameters.AddWithValue("@Aciklama", (object?)stokKarti.Aciklama ?? DBNull.Value);
            command.Parameters.AddWithValue("@UrunAile", (object?)stokKarti.UrunAile ?? DBNull.Value);
            command.Parameters.AddWithValue("@UstUrunStokKodu", (object?)stokKarti.UstUrunStokKodu ?? DBNull.Value);
            command.Parameters.AddWithValue("@GerekliAdet", stokKarti.GerekliAdet);
            command.Parameters.AddWithValue("@BayiId", (object?)stokKarti.BayiId ?? DBNull.Value);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<bool> StokKartiSilAsync(int stokKartiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // Transaction kullanarak tüm silme işlemlerini atomik hale getir
            using var transaction = await connection.BeginTransactionAsync();

            try
            {
                // Önce silinecek stok kartını getir (aynı connection ve transaction içinde)
                const string getQuery = @"
                    SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                    FROM stok_kartlari 
                    WHERE stok_karti_id = @StokKartiId";

                StokKarti? stokKarti = null;
                using (var getCommand = new NpgsqlCommand(getQuery, connection, transaction))
                {
                    getCommand.Parameters.AddWithValue("@StokKartiId", stokKartiId);
                    using var reader = await getCommand.ExecuteReaderAsync();
                    
                    if (await reader.ReadAsync())
                    {
                        stokKarti = new StokKarti
                        {
                            StokKartiId = reader.GetInt32(0),
                            StokKodu = reader.GetString(1),
                            UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                            Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                            StokAdi = reader.GetString(4),
                            Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                            UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                            UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                            GerekliAdet = reader.GetInt32(8),
                            BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                            OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                        };
                    }
                }

                if (stokKarti == null)
                {
                    await transaction.RollbackAsync();
                    return false;
                }

                // Eğer bu bir ana ürün ise (ust_urun_stok_kodu NULL veya boş), alt ürünlerini de sil
                if (string.IsNullOrWhiteSpace(stokKarti.UstUrunStokKodu))
                {
                    // Alt ürünleri sil
                    const string altUrunSilQuery = @"
                        DELETE FROM stok_kartlari 
                        WHERE ust_urun_stok_kodu = @StokKodu";

                    using var altUrunCommand = new NpgsqlCommand(altUrunSilQuery, connection, transaction);
                    altUrunCommand.Parameters.AddWithValue("@StokKodu", stokKarti.StokKodu);
                    await altUrunCommand.ExecuteNonQueryAsync();
                }

                // Ana ürünü sil
                const string query = "DELETE FROM stok_kartlari WHERE stok_karti_id = @StokKartiId";

                using var command = new NpgsqlCommand(query, connection, transaction);
                command.Parameters.AddWithValue("@StokKartiId", stokKartiId);

                var affectedRows = await command.ExecuteNonQueryAsync();

                if (affectedRows > 0)
                {
                    await transaction.CommitAsync();
                    return true;
                }
                else
                {
                    await transaction.RollbackAsync();
                    return false;
                }
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<StokKarti>> AnaUrunleriGetirAsync()
        {
            var stokKartlari = new List<StokKarti>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                WHERE ust_urun_stok_kodu IS NULL OR ust_urun_stok_kodu = ''
                ORDER BY stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                stokKartlari.Add(new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.IsDBNull(7) ? null : reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                });
            }

            return stokKartlari;
        }

        public async Task<List<StokKarti>> AltUrunleriGetirAsync(string ustUrunStokKodu)
        {
            var stokKartlari = new List<StokKarti>();
            
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT stok_karti_id, stok_kodu, urun_kodu, barkod, stok_adi, aciklama, urun_aile, ust_urun_stok_kodu, gerekli_adet, bayi_id, olusturma_tarihi 
                FROM stok_kartlari 
                WHERE ust_urun_stok_kodu = @UstUrunStokKodu
                ORDER BY stok_adi";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@UstUrunStokKodu", ustUrunStokKodu);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                stokKartlari.Add(new StokKarti
                {
                    StokKartiId = reader.GetInt32(0),
                    StokKodu = reader.GetString(1),
                    UrunKodu = reader.IsDBNull(2) ? null : reader.GetString(2),
                    Barkod = reader.IsDBNull(3) ? null : reader.GetString(3),
                    StokAdi = reader.GetString(4),
                    Aciklama = reader.IsDBNull(5) ? null : reader.GetString(5),
                    UrunAile = reader.IsDBNull(6) ? null : reader.GetString(6),
                    UstUrunStokKodu = reader.GetString(7),
                    GerekliAdet = reader.GetInt32(8),
                    BayiId = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                    OlusturmaTarihi = reader.IsDBNull(10) ? null : reader.GetDateTime(10)
                });
            }

            return stokKartlari;
        }
    }
}
