using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.DAL
{
    public interface IGirisFaturaRepository
    {
        Task<int> FaturaEkleAsync(GirisFatura fatura);
        Task<bool> FaturaDetayEkleAsync(FaturaDetay detay);
        Task<GirisFatura?> FaturaIdIleGetirAsync(int faturaId);
        Task<string> YeniFaturaNoOlusturAsync(int bayiId);
        Task<List<GirisFatura>> TumFaturalariGetirAsync();
        Task<List<GirisFatura>> BayiFaturalariniGetirAsync(int bayiId);
        Task<List<FaturaDetay>> FaturaDetaylariniGetirAsync(int faturaId);
    }
}

