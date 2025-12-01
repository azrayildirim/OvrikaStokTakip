using System.Configuration;
using Npgsql;

namespace OvrikaStokTakip.DAL
{
    public class DatabaseConnection
    {
        private static string? _connectionString;

        public static string GetConnectionString()
        {
            if (string.IsNullOrEmpty(_connectionString))
            {
                _connectionString = ConfigurationManager.ConnectionStrings["PostgreSQLConnection"]?.ConnectionString;
                
                if (string.IsNullOrEmpty(_connectionString))
                {
                    throw new InvalidOperationException("Connection string bulunamadı. Lütfen App.config dosyasını kontrol edin.");
                }
            }

            return _connectionString;
        }

        public static NpgsqlConnection CreateConnection()
        {
            return new NpgsqlConnection(GetConnectionString());
        }
    }
}

