-- ============================================
-- OVRIKA STOK TAKİP SİSTEMİ - VERİTABANI TABLOLARI
-- PostgreSQL
-- ============================================

-- Roller Tablosu
CREATE TABLE IF NOT EXISTS roller (
    rol_id SERIAL PRIMARY KEY,
    rol_adi VARCHAR(50) NOT NULL UNIQUE,
    aciklama TEXT
);

-- Roller için varsayılan veriler
INSERT INTO roller (rol_id, rol_adi, aciklama) VALUES
    (1, 'Admin', 'Sistem yöneticisi - Tüm yetkilere sahip'),
    (2, 'Depo', 'Depo yöneticisi - Stok yönetimi yetkisi'),
    (3, 'Bayi', 'Bayi kullanıcısı - Sınırlı yetkiler')
ON CONFLICT (rol_id) DO NOTHING;

-- Bayiler Tablosu
CREATE TABLE IF NOT EXISTS bayiler (
    bayi_id SERIAL PRIMARY KEY,
    bayi_adi VARCHAR(200) NOT NULL,
    adres TEXT,
    telefon VARCHAR(20),
    email VARCHAR(100),
    olusturma_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);

-- Kullanıcılar Tablosu
CREATE TABLE IF NOT EXISTS kullanicilar (
    kullanici_id SERIAL PRIMARY KEY,
    kullanici_adi VARCHAR(50) UNIQUE NOT NULL,
    sifre_hash VARCHAR(100) NOT NULL,
    bayi_id INT,
    rol_id INT,
    
    CONSTRAINT fk_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE SET NULL,
    CONSTRAINT fk_rol FOREIGN KEY (rol_id) REFERENCES roller(rol_id) ON DELETE RESTRICT
);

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
    ust_urun_stok_kodu VARCHAR(50),
    gerekli_adet INT DEFAULT 1, -- Alt ürün ise ana ürünü oluşturmak için gerekli adet
    olusturma_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    
    -- Eğer ust_urun_stok_kodu NULL veya boş ise ana ürün, değilse alt ürün
    CONSTRAINT fk_ust_urun FOREIGN KEY (ust_urun_stok_kodu) REFERENCES stok_kartlari(stok_kodu) ON DELETE SET NULL,
    CONSTRAINT chk_gerekli_adet CHECK (gerekli_adet > 0)
);

-- İrsaliyeler Tablosu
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

-- İrsaliye Detayları Tablosu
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

-- Bayi Stok Tablosu (Her bayinin stokları)
CREATE TABLE IF NOT EXISTS bayi_stok (
    bayi_stok_id SERIAL PRIMARY KEY,
    bayi_id INT NOT NULL,
    stok_karti_id INT NOT NULL,
    miktar INT DEFAULT 0,
    son_guncelleme_tarihi TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    
    CONSTRAINT fk_bayi_stok_bayi FOREIGN KEY (bayi_id) REFERENCES bayiler(bayi_id) ON DELETE CASCADE,
    CONSTRAINT fk_bayi_stok_stok FOREIGN KEY (stok_karti_id) REFERENCES stok_kartlari(stok_karti_id) ON DELETE CASCADE,
    CONSTRAINT uq_bayi_stok UNIQUE (bayi_id, stok_karti_id)
);

-- ============================================
-- İNDEKSLER (Performans için)
-- ============================================

-- Kullanıcılar indeksleri
CREATE INDEX IF NOT EXISTS idx_kullanici_adi ON kullanicilar(kullanici_adi);
CREATE INDEX IF NOT EXISTS idx_kullanici_bayi ON kullanicilar(bayi_id);
CREATE INDEX IF NOT EXISTS idx_kullanici_rol ON kullanicilar(rol_id);

-- Bayiler indeksleri
CREATE INDEX IF NOT EXISTS idx_bayi_adi ON bayiler(bayi_adi);

-- Stok kartları indeksleri
CREATE INDEX IF NOT EXISTS idx_stok_kodu ON stok_kartlari(stok_kodu);
CREATE INDEX IF NOT EXISTS idx_urun_kodu ON stok_kartlari(urun_kodu);
CREATE INDEX IF NOT EXISTS idx_barkod ON stok_kartlari(barkod);
CREATE INDEX IF NOT EXISTS idx_ust_urun_stok_kodu ON stok_kartlari(ust_urun_stok_kodu);

-- İrsaliyeler indeksleri
CREATE INDEX IF NOT EXISTS idx_irsaliye_no ON irsaliyeler(irsaliye_no);
CREATE INDEX IF NOT EXISTS idx_irsaliye_tipi ON irsaliyeler(irsaliye_tipi);
CREATE INDEX IF NOT EXISTS idx_irsaliye_bayi ON irsaliyeler(bayi_id);
CREATE INDEX IF NOT EXISTS idx_irsaliye_tarih ON irsaliyeler(irsaliye_tarihi);
CREATE INDEX IF NOT EXISTS idx_irsaliye_durum ON irsaliyeler(durum);

-- İrsaliye detayları indeksleri
CREATE INDEX IF NOT EXISTS idx_irsaliye_detay_irsaliye ON irsaliye_detaylari(irsaliye_id);
CREATE INDEX IF NOT EXISTS idx_irsaliye_detay_stok ON irsaliye_detaylari(stok_karti_id);

-- Bayi stok indeksleri
CREATE INDEX IF NOT EXISTS idx_bayi_stok_bayi ON bayi_stok(bayi_id);
CREATE INDEX IF NOT EXISTS idx_bayi_stok_stok ON bayi_stok(stok_karti_id);

-- ============================================
-- ÖRNEK VERİLER (İsteğe bağlı)
-- ============================================

-- Örnek Admin kullanıcısı (şifre: admin123)
-- BCrypt hash: $2a$10$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy
-- INSERT INTO kullanicilar (kullanici_adi, sifre_hash, rol_id) 
-- VALUES ('admin', '$2a$10$N9qo8uLOickgx2ZMRZoMyeIjZAgcfl7p92ldGxad68LJZdL17lhWy', 1);

-- ============================================
-- TABLO BİLGİLERİ
-- ============================================
-- roller: Kullanıcı rolleri (Admin, Depo, Bayi)
-- bayiler: Bayi bilgileri
-- kullanicilar: Sistem kullanıcıları
-- stok_kartlari: Ürün/Stok kartları
--   - ust_urun_stok_kodu: NULL veya boş ise ana ürün, değilse alt ürün
--   - gerekli_adet: Alt ürün ise, ana ürünü oluşturmak için gerekli adet (varsayılan: 1)
--   - Alt ürünler üst ürünün stok_kodu'na referans verir
-- irsaliyeler: Gelen ve sevk irsaliyeleri
--   - irsaliye_tipi: 'GELEN' (depoya giriş) veya 'SEVK' (bayiden çıkış)
--   - durum: 'BEKLEMEDE', 'TAMAMLANDI', 'IPTAL'
-- irsaliye_detaylari: İrsaliye satırları (stok kartları ile eşleşir)
-- bayi_stok: Her bayinin stok miktarları
-- ============================================

