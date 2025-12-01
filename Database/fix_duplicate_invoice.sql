-- Sevk İrsaliyesi için "1" numaralı kaydı sil
-- Basitleştirilmiş versiyon

-- Doğrudan irsaliyeyi sil
DELETE FROM irsaliyeler 
WHERE irsaliye_no = '1' AND irsaliye_tipi = 'SEVK';

-- Kontrol: Kalan sevk irsaliyelerini göster
SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, durum 
FROM irsaliyeler 
WHERE irsaliye_tipi = 'SEVK'
ORDER BY irsaliye_no;
