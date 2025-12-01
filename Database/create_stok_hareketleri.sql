CREATE TABLE IF NOT EXISTS stok_hareketleri (
    hareket_id SERIAL PRIMARY KEY,
    stok_karti_id INT NOT NULL,
    kullanici_id INT, -- NULL olabilir (örn. sistem otomatik işlemleri veya silinmiş kullanıcı)
    islem_tipi VARCHAR(20) NOT NULL, -- 'GIRIS', 'CIKIS', 'DUZELTME' vb.
    miktar INT NOT NULL,
    tarih TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    aciklama TEXT,
    
    CONSTRAINT fk_hareket_stok FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE CASCADE,
    CONSTRAINT fk_hareket_kullanici FOREIGN KEY (kullanici_id) REFERENCES kullanicilar(kullanici_id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS idx_hareket_stok ON stok_hareketleri(stok_karti_id);
CREATE INDEX IF NOT EXISTS idx_hareket_kullanici ON stok_hareketleri(kullanici_id);
CREATE INDEX IF NOT EXISTS idx_hareket_tarih ON stok_hareketleri(tarih);
