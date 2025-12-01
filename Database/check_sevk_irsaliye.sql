-- Sevk irsaliyelerini kontrol et
SELECT irsaliye_id, irsaliye_no, irsaliye_tipi, durum 
FROM irsaliyeler 
WHERE irsaliye_tipi = 'SEVK'
ORDER BY irsaliye_no;

-- Eğer "1" numaralı sevk irsaliyesi varsa ve silinmesi gerekiyorsa:
-- DELETE FROM irsaliye_detaylari WHERE irsaliye_id IN (SELECT irsaliye_id FROM irsaliyeler WHERE irsaliye_no = '1' AND irsaliye_tipi = 'SEVK');
-- DELETE FROM irsaliyeler WHERE irsaliye_no = '1' AND irsaliye_tipi = 'SEVK';
