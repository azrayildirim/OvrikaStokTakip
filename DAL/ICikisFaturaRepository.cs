using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface ICikisFaturaRepository
    {
        Task<int> FaturaEkleAsync(CikisFatura fatura);
        Task<bool> FaturaDetayEkleAsync(CikisFaturaDetay detay);
        Task<CikisFatura?> FaturaIdIleGetirAsync(int faturaId);
        Task<string> YeniFaturaNoOlusturAsync(int bayiId);
        Task<List<CikisFatura>> TumFaturalariGetirAsync();
        Task<List<CikisFatura>> BayiCikisFaturalariniGetirAsync(int bayiId);
        Task<List<CikisFaturaDetay>> FaturaDetaylariniGetirAsync(int faturaId);
    }
}

