using OvrikaStokTakip.Models;

namespace OvrikaStokTakip.Validation
{
    /// <summary>
    /// Validator interface for StokKarti
    /// </summary>
    public interface IStokKartiValidator
    {
        (bool IsValid, List<string> Errors) Validate(StokKarti stokKarti);
    }
}

