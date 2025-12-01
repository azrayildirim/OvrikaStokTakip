using Npgsql;
using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public class StokHareketRepository : IStokHareketRepository
    {
        public async Task HareketEkleAsync(int stokKartiId, int? kullaniciId, string islemTipi, int miktar, string aciklama)
        {
            using var connection = DatabaseConnection.CreateConnection();
            await connection.OpenAsync();

            const string query = @"
                INSERT INTO stok_hareketleri (stok_karti_id, kullanici_id, islem_tipi, miktar, aciklama)
                VALUES (@StokKartiId, @KullaniciId, @IslemTipi, @Miktar, @Aciklama)";

            using var command = new NpgsqlCommand(query, connection);
            command.Parameters.AddWithValue("@StokKartiId", stokKartiId);
            command.Parameters.AddWithValue("@KullaniciId", (object?)kullaniciId ?? DBNull.Value);
            command.Parameters.AddWithValue("@IslemTipi", islemTipi);
            command.Parameters.AddWithValue("@Miktar", miktar);
            command.Parameters.AddWithValue("@Aciklama", (object?)aciklama ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();
        }
    }
}
