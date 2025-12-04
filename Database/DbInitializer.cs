using Npgsql;
using OvrikaStokTakip.DAL;

namespace OvrikaStokTakip.Database
{
    public static class DbInitializer
    {
        public static async Task InitializeAsync()
        {
            try
            {
                using var connection = DatabaseConnection.CreateConnection();
                await connection.OpenAsync();

                // 1. Stok Hareketleri Tablosu (Yeni Şema)
                // Önce tablo var mı ve bayi_id kolonu var mı kontrol et
                string checkTableSql = @"
                    SELECT COUNT(*) 
                    FROM information_schema.columns 
                    WHERE table_name = 'stok_hareketleri' AND column_name = 'bayi_id'";
                
                using (var checkCmd = new NpgsqlCommand(checkTableSql, connection))
                {
                    var bayiIdColumnExists = Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0;
                    
                    if (!bayiIdColumnExists)
                    {
                        // Eski şemada tablo var, yeniden oluştur
                        string dropTableSql = "DROP TABLE IF EXISTS stok_hareketleri CASCADE;";
                        using (var dropCmd = new NpgsqlCommand(dropTableSql, connection))
                        {
                            await dropCmd.ExecuteNonQueryAsync();
                        }
                    }
                }

                string createTableSql = @"
                    CREATE TABLE IF NOT EXISTS stok_hareketleri (
                        hareket_id SERIAL PRIMARY KEY,
                        bayi_id INT NOT NULL,
                        stok_karti_id INT NOT NULL,
                        hareket_tarihi TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        hareket_tipi INT NOT NULL CHECK (hareket_tipi IN (1, 2)),
                        miktar INT NOT NULL CHECK (miktar > 0),
                        referans_belge_id INT,
                        referans_belge_tipi VARCHAR(20),
                        CONSTRAINT fk_hareket_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE RESTRICT,
                        CONSTRAINT fk_hareket_stok FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE RESTRICT
                    );
                    CREATE INDEX IF NOT EXISTS idx_hareket_bayi ON stok_hareketleri(bayi_id);
                    CREATE INDEX IF NOT EXISTS idx_hareket_stok ON stok_hareketleri(stok_karti_id);
                    CREATE INDEX IF NOT EXISTS idx_hareket_tarih ON stok_hareketleri(hareket_tarihi);
                    CREATE INDEX IF NOT EXISTS idx_hareket_tipi ON stok_hareketleri(hareket_tipi);
                ";

                using (var cmd = new NpgsqlCommand(createTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Bayi Stok Tablosu
                string createBayiStokTableSql = @"
                    CREATE TABLE IF NOT EXISTS bayi_stok (
                        bayi_stok_id SERIAL PRIMARY KEY,
                        bayi_id INT NOT NULL,
                        stok_karti_id INT NOT NULL,
                        miktar INT NOT NULL DEFAULT 0,
                        son_guncelleme_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                        CONSTRAINT fk_bayi_stok_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE CASCADE,
                        CONSTRAINT fk_bayi_stok_stok FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE CASCADE,
                        CONSTRAINT uq_bayi_stok UNIQUE (bayi_id, stok_karti_id)
                    );
                    CREATE INDEX IF NOT EXISTS idx_bayi_stok_bayi ON bayi_stok(bayi_id);
                    CREATE INDEX IF NOT EXISTS idx_bayi_stok_stok ON bayi_stok(stok_karti_id);
                ";

                using (var cmd = new NpgsqlCommand(createBayiStokTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 3. İrsaliyeler Tablosu
                string createIrsaliyelerTableSql = @"
                    CREATE TABLE IF NOT EXISTS irsaliyeler (
                        irsaliye_id SERIAL PRIMARY KEY,
                        irsaliye_no VARCHAR(50) UNIQUE NOT NULL,
                        irsaliye_tipi VARCHAR(10) NOT NULL CHECK (irsaliye_tipi IN ('GELEN', 'SEVK')),
                        bayi_id INT NOT NULL,
                        irsaliye_tarihi DATE NOT NULL DEFAULT CURRENT_DATE,
                        durum VARCHAR(20) DEFAULT 'BEKLEMEDE' CHECK (durum IN ('BEKLEMEDE', 'TAMAMLANDI', 'IPTAL')),
                        aciklama TEXT,
                        olusturan_kullanici_id INT,
                        olusturma_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
                        tamamlanma_tarihi TIMESTAMP,
                        CONSTRAINT fk_irsaliye_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE RESTRICT,
                        CONSTRAINT fk_irsaliye_kullanici FOREIGN KEY (olusturan_kullanici_id) REFERENCES kullanicilar(kullanici_id) ON DELETE SET NULL
                    );
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_no ON irsaliyeler(irsaliye_no);
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_tipi ON irsaliyeler(irsaliye_tipi);
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_bayi ON irsaliyeler(bayi_id);
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_tarih ON irsaliyeler(irsaliye_tarihi);
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_durum ON irsaliyeler(durum);
                ";

                using (var cmd = new NpgsqlCommand(createIrsaliyelerTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 4. İrsaliye Detayları Tablosu
                string createIrsaliyeDetaylariTableSql = @"
                    CREATE TABLE IF NOT EXISTS irsaliye_detaylari (
                        irsaliye_detay_id SERIAL PRIMARY KEY,
                        irsaliye_id INT NOT NULL,
                        stok_karti_id INT NOT NULL,
                        miktar INT NOT NULL CHECK (miktar > 0),
                        birim_fiyat DECIMAL(18,2),
                        toplam_tutar DECIMAL(18,2),
                        siparis_numarasi VARCHAR(50),
                        bildirim_no VARCHAR(50),
                        sap_belge_no VARCHAR(50),
                        aciklama TEXT,
                        CONSTRAINT fk_irsaliye_detay_irsaliye FOREIGN KEY (irsaliye_id) REFERENCES irsaliyeler(irsaliye_id) ON DELETE CASCADE,
                        CONSTRAINT fk_irsaliye_detay_stok FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE RESTRICT,
                        CONSTRAINT uq_irsaliye_stok UNIQUE (irsaliye_id, stok_karti_id)
                    );
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_detay_irsaliye ON irsaliye_detaylari(irsaliye_id);
                    CREATE INDEX IF NOT EXISTS idx_irsaliye_detay_stok ON irsaliye_detaylari(stok_karti_id);
                ";

                using (var cmd = new NpgsqlCommand(createIrsaliyeDetaylariTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 5. Giriş Faturaları Tablosu
                string createGirisFaturalariTableSql = @"
                    CREATE TABLE IF NOT EXISTS giris_faturalari (
                        fatura_id SERIAL PRIMARY KEY,
                        bayi_id INT NOT NULL,
                        fatura_no VARCHAR(50) NOT NULL UNIQUE,
                        irsaliye_no VARCHAR(50),
                        fatura_tarihi DATE NOT NULL DEFAULT CURRENT_DATE,
                        CONSTRAINT fk_giris_fatura_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE RESTRICT
                    );
                    CREATE INDEX IF NOT EXISTS idx_giris_fatura_bayi ON giris_faturalari(bayi_id);
                    CREATE INDEX IF NOT EXISTS idx_giris_fatura_no ON giris_faturalari(fatura_no);
                    CREATE INDEX IF NOT EXISTS idx_giris_fatura_tarih ON giris_faturalari(fatura_tarihi);
                ";

                using (var cmd = new NpgsqlCommand(createGirisFaturalariTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 6. Fatura Detayları Tablosu
                string createFaturaDetaylariTableSql = @"
                    CREATE TABLE IF NOT EXISTS fatura_detaylari (
                        fatura_detay_id SERIAL PRIMARY KEY,
                        fatura_id INT NOT NULL,
                        stok_karti_id INT NOT NULL,
                        miktar INT NOT NULL CHECK (miktar > 0),
                        birim_fiyat NUMERIC(10, 2) NOT NULL,
                        CONSTRAINT fk_detay_fatura FOREIGN KEY (fatura_id) REFERENCES giris_faturalari(fatura_id) ON DELETE CASCADE,
                        CONSTRAINT fk_detay_stok_karti FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE RESTRICT,
                        UNIQUE (fatura_id, stok_karti_id)
                    );
                    CREATE INDEX IF NOT EXISTS idx_fatura_detay_fatura ON fatura_detaylari(fatura_id);
                    CREATE INDEX IF NOT EXISTS idx_fatura_detay_stok ON fatura_detaylari(stok_karti_id);
                ";

                using (var cmd = new NpgsqlCommand(createFaturaDetaylariTableSql, connection))
                {
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Ovrika Kullanıcısı
                // Şifre: Ovrika2025. (Hashlenmiş hali lazım ama AuthenticationService'de hardcode edeceğiz, 
                // veritabanında sadece var olması yeterli, şifresi önemsiz çünkü oradan doğrulamayacağız)
                // Ancak FK hatası almamak için var olmalı.
                string checkUserSql = "SELECT COUNT(*) FROM kullanicilar WHERE kullanici_adi = 'ovrika'";
                using (var cmd = new NpgsqlCommand(checkUserSql, connection))
                {
                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    if (count == 0)
                    {
                        // Rastgele bir hash koyuyoruz, çünkü koddan doğrulayacağız
                        string insertUserSql = @"
                            INSERT INTO kullanicilar (kullanici_adi, sifre_hash, rol_id) 
                            VALUES ('ovrika', '$2a$11$OvrikaHiddenUserHashPlaceholder...', 1)";
                        
                        using (var insertCmd = new NpgsqlCommand(insertUserSql, connection))
                        {
                            await insertCmd.ExecuteNonQueryAsync();
                        }
                    }
                }

                // 3. Stok Kartları Tablosu - Bayi ID Kolonu Kontrolü
                string checkColumnSql = @"
                    SELECT COUNT(*) 
                    FROM information_schema.columns 
                    WHERE table_name = 'stok_kartlari' AND column_name = 'bayi_id'";

                using (var cmd = new NpgsqlCommand(checkColumnSql, connection))
                {
                    var count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                    if (count == 0)
                    {
                        string addColumnSql = "ALTER TABLE stok_kartlari ADD COLUMN bayi_id INT NULL";
                        using (var alterCmd = new NpgsqlCommand(addColumnSql, connection))
                        {
                            await alterCmd.ExecuteNonQueryAsync();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Log or handle error
                System.Diagnostics.Debug.WriteLine($"DB Init Error: {ex.Message}");
            }
        }
    }
}
