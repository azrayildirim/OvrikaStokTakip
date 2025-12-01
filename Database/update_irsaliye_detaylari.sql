-- ============================================
-- İRSALİYE DETAYLARI TABLOSUNA YENİ ALANLAR EKLEME
-- PostgreSQL
-- ============================================

-- Sipariş Numarası alanını ekle
ALTER TABLE irsaliye_detaylari 
ADD COLUMN IF NOT EXISTS siparis_numarasi VARCHAR(50);

-- Bildirim No alanını ekle
ALTER TABLE irsaliye_detaylari 
ADD COLUMN IF NOT EXISTS bildirim_no VARCHAR(50);

-- SAP Belge No alanını ekle
ALTER TABLE irsaliye_detaylari 
ADD COLUMN IF NOT EXISTS sap_belge_no VARCHAR(50);

-- İndeksler ekle (performans için)
CREATE INDEX IF NOT EXISTS idx_siparis_numarasi ON irsaliye_detaylari(siparis_numarasi);
CREATE INDEX IF NOT EXISTS idx_bildirim_no ON irsaliye_detaylari(bildirim_no);
CREATE INDEX IF NOT EXISTS idx_sap_belge_no ON irsaliye_detaylari(sap_belge_no);

-- ============================================
-- KONTROL SORGUSU
-- ============================================
-- SELECT column_name, data_type, character_maximum_length
-- FROM information_schema.columns
-- WHERE table_name = 'irsaliye_detaylari'
-- ORDER BY ordinal_position;

