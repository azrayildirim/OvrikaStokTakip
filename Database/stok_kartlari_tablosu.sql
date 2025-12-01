-- Stok Kartları Tablosu
CREATE TABLE IF NOT EXISTS stok_kartlari (
    stok_karti_id SERIAL PRIMARY KEY,
    stok_kodu VARCHAR(50) UNIQUE NOT NULL,
    urun_kodu VARCHAR(50) UNIQUE,
    barkod VARCHAR(100) UNIQUE,
    stok_adi VARCHAR(200) NOT NULL,
    aciklama TEXT,
    birim VARCHAR(20),
    fiyat DECIMAL(18,2),
    stok_miktari INT DEFAULT 0,
    ana_urun_mu BOOLEAN DEFAULT FALSE,
    olusturma_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Stok Alt Ürünler İlişki Tablosu (Ana ürün - Alt ürün ilişkisi)
CREATE TABLE IF NOT EXISTS stok_alt_urunler (
    stok_alt_urun_id SERIAL PRIMARY KEY,
    ana_urun_id INT NOT NULL,
    alt_urun_id INT NOT NULL,
    gerekli_miktar DECIMAL(18,2) NOT NULL DEFAULT 1,
    olusturma_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT fk_ana_urun FOREIGN KEY (ana_urun_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE CASCADE,
    CONSTRAINT fk_alt_urun FOREIGN KEY (alt_urun_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE CASCADE,
    CONSTRAINT uq_ana_alt_urun UNIQUE (ana_urun_id, alt_urun_id),
    CONSTRAINT chk_farkli_urun CHECK (ana_urun_id != alt_urun_id)
);

-- İndeksler
CREATE INDEX IF NOT EXISTS idx_stok_kodu ON stok_kartlari(stok_kodu);
CREATE INDEX IF NOT EXISTS idx_urun_kodu ON stok_kartlari(urun_kodu);
CREATE INDEX IF NOT EXISTS idx_barkod ON stok_kartlari(barkod);
CREATE INDEX IF NOT EXISTS idx_ana_urun ON stok_alt_urunler(ana_urun_id);
CREATE INDEX IF NOT EXISTS idx_alt_urun ON stok_alt_urunler(alt_urun_id);

