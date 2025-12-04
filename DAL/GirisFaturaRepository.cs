using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class GirisFaturaRepository : IGirisFaturaRepository
    {
        public async Task<int> FaturaEkleAsync(GirisFatura fatura)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO giris_faturalari (bayi_id, fatura_no, irsaliye_no, fatura_tarihi)
                VALUES (@BayiId, @FaturaNo, @IrsaliyeNo, @FaturaTarihi)
                RETURNING fatura_id";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", fatura.BayiId);
            command.Parameters.AddWithValue("@FaturaNo", fatura.FaturaNo);
            command.Parameters.AddWithValue("@IrsaliyeNo", (object?)fatura.IrsaliyeNo ?? DBNull.Value);
            command.Parameters.AddWithValue("@FaturaTarihi", fatura.FaturaTarihi.Date);

            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> FaturaDetayEkleAsync(FaturaDetay detay)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO fatura_detaylari (fatura_id, stok_karti_id, miktar, birim_fiyat)
                VALUES (@FaturaId, @StokKartiId, @Miktar, @BirimFiyat)
                ON CONFLICT (fatura_id, stok_karti_id) DO UPDATE
                SET miktar = fatura_detaylari.miktar + EXCLUDED.miktar";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@FaturaId", detay.FaturaId);
            command.Parameters.AddWithValue("@StokKartiId", detay.StokKartiId);
            command.Parameters.AddWithValue("@Miktar", detay.Miktar);
            command.Parameters.AddWithValue("@BirimFiyat", detay.BirimFiyat);

            var affectedRows = await command.ExecuteNonQueryAsync();
            return affectedRows > 0;
        }

        public async Task<GirisFatura?> FaturaIdIleGetirAsync(int faturaId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT fatura_id, bayi_id, fatura_no, irsaliye_no, fatura_tarihi
                FROM giris_faturalari
                WHERE fatura_id = @FaturaId";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@FaturaId", faturaId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new GirisFatura
                {
                    FaturaId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2),
                    IrsaliyeNo = reader.IsDBNull(3) ? null : reader.GetString(3),
                    FaturaTarihi = reader.GetDateTime(4)
                };
            }

            return null;
        }

        public async Task<string> YeniFaturaNoOlusturAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            // Bugünün tarihine göre fatura numarası oluştur: FAT-YYYYMMDD-XXX
            var bugun = DateTime.Now;
            var tarihPrefix = bugun.ToString("yyyyMMdd");
            var prefix = $"FAT-{tarihPrefix}-";

            // Bugün oluşturulan son fatura numarasını bul
            const string query = @"
                SELECT fatura_no
                FROM giris_faturalari
                WHERE fatura_no LIKE @Prefix
                ORDER BY fatura_no DESC
                LIMIT 1";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@Prefix", $"{prefix}%");

            var lastFaturaNo = await command.ExecuteScalarAsync() as string;

            if (string.IsNullOrEmpty(lastFaturaNo))
            {
                return $"{prefix}001";
            }

            // Son numaradan sonraki numarayı oluştur
            var lastNumber = lastFaturaNo.Substring(prefix.Length);
            if (int.TryParse(lastNumber, out var num))
            {
                return $"{prefix}{(num + 1):D3}";
            }

            return $"{prefix}001";
        }

        public async Task<List<GirisFatura>> TumFaturalariGetirAsync()
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT f.fatura_id, f.bayi_id, f.fatura_no, f.irsaliye_no, f.fatura_tarihi,
                       b.bayi_adi
                FROM giris_faturalari f
                LEFT JOIN bayiler b ON f.bayi_id = b.bayi_id
                ORDER BY f.fatura_tarihi DESC, f.fatura_id DESC";

            var faturalar = new List<GirisFatura>();

            using var command = new NpgsqlCommand(query, connection);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var fatura = new GirisFatura
                {
                    FaturaId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2),
                    IrsaliyeNo = reader.IsDBNull(3) ? null : reader.GetString(3),
                    FaturaTarihi = reader.GetDateTime(4),
                    Bayi = reader.IsDBNull(5) ? null : new Bayi
                    {
                        BayiId = reader.GetInt32(1),
                        BayiAdi = reader.GetString(5)
                    }
                };
                faturalar.Add(fatura);
            }

            return faturalar;
        }

        public async Task<List<GirisFatura>> BayiFaturalariniGetirAsync(int bayiId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT f.fatura_id, f.bayi_id, f.fatura_no, f.irsaliye_no, f.fatura_tarihi,
                       b.bayi_adi
                FROM giris_faturalari f
                LEFT JOIN bayiler b ON f.bayi_id = b.bayi_id
                WHERE f.bayi_id = @BayiId
                ORDER BY f.fatura_tarihi DESC, f.fatura_id DESC";

            var faturalar = new List<GirisFatura>();

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var fatura = new GirisFatura
                {
                    FaturaId = reader.GetInt32(0),
                    BayiId = reader.GetInt32(1),
                    FaturaNo = reader.GetString(2),
                    IrsaliyeNo = reader.IsDBNull(3) ? null : reader.GetString(3),
                    FaturaTarihi = reader.GetDateTime(4),
                    Bayi = reader.IsDBNull(5) ? null : new Bayi
                    {
                        BayiId = reader.GetInt32(1),
                        BayiAdi = reader.GetString(5)
                    }
                };
                faturalar.Add(fatura);
            }

            return faturalar;
        }

        public async Task<List<FaturaDetay>> FaturaDetaylariniGetirAsync(int faturaId)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                SELECT fd.fatura_detay_id, fd.fatura_id, fd.stok_karti_id, fd.miktar, fd.birim_fiyat,
                       sk.stok_kodu, sk.stok_adi, sk.barkod, sk.ust_urun_stok_kodu
                FROM fatura_detaylari fd
                INNER JOIN stok_kartlari sk ON fd.stok_karti_id = sk.stok_karti_id
                WHERE fd.fatura_id = @FaturaId
                ORDER BY fd.fatura_detay_id";

            var detaylar = new List<FaturaDetay>();

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@FaturaId", faturaId);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                var detay = new FaturaDetay
                {
                    FaturaDetayId = reader.GetInt32(0),
                    FaturaId = reader.GetInt32(1),
                    StokKartiId = reader.GetInt32(2),
                    Miktar = reader.GetInt32(3),
                    BirimFiyat = reader.GetDecimal(4),
                    StokKarti = new StokKarti
                    {
                        StokKartiId = reader.GetInt32(2),
                        StokKodu = reader.GetString(5),
                        StokAdi = reader.GetString(6),
                        Barkod = reader.IsDBNull(7) ? null : reader.GetString(7),
                        UstUrunStokKodu = reader.IsDBNull(8) ? null : reader.GetString(8)
                    }
                };
                detaylar.Add(detay);
            }

            return detaylar;
        }
    }
}

