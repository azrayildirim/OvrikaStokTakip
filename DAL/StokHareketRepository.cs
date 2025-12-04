using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class StokHareketRepository : IStokHareketRepository
    {
        public async Task HareketEkleAsync(int bayiId, int stokKartiId, int hareketTipi, int miktar, int? referansBelgeId = null, string? referansBelgeTipi = null)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO stok_hareketleri (bayi_id, stok_karti_id, hareket_tarihi, hareket_tipi, miktar, referans_belge_id, referans_belge_tipi)
                VALUES (@BayiId, @StokKartiId, CURRENT_TIMESTAMP, @HareketTipi, @Miktar, @ReferansBelgeId, @ReferansBelgeTipi)";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@BayiId", bayiId);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@HareketTipi", hareketTipi);
            command.Parameters.AddWithValue("@Miktar", miktar);
            command.Parameters.AddWithValue("@ReferansBelgeId", (object?)referansBelgeId ?? DBNull.Value);
            command.Parameters.AddWithValue("@ReferansBelgeTipi", (object?)referansBelgeTipi ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();
        }
    }
}
