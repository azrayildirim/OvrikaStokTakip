namespace OvrikaStokTakip.Exceptions
{
    /// <summary>
    /// Base exception class for all StokTakip exceptions
    /// </summary>
    public class StokTakipException : Exception
    {
        public StokTakipException(string message) : base(message)
        {
        }

        public StokTakipException(string message, Exception innerException) : base(message, innerException)
        {
        }
    }

    /// <summary>
    /// Exception thrown when a stock card is not found
    /// </summary>
    public class StokKartiNotFoundException : StokTakipException
    {
        public int? StokKartiId { get; }
        public string? StokKodu { get; }
        public string? Barkod { get; }

        public StokKartiNotFoundException(string message) : base(message)
        {
        }

        public StokKartiNotFoundException(int stokKartiId) : base($"Stok kartı bulunamadı. ID: {stokKartiId}")
        {
            StokKartiId = stokKartiId;
        }

        public StokKartiNotFoundException(string message, int stokKartiId) : base(message)
        {
            StokKartiId = stokKartiId;
        }
    }

    /// <summary>
    /// Exception thrown when stock operation fails due to insufficient stock
    /// </summary>
    public class YetersizStokException : StokTakipException
    {
        public int StokKartiId { get; }
        public int GerekliMiktar { get; }
        public int MevcutMiktar { get; }

        public YetersizStokException(int stokKartiId, int gerekliMiktar, int mevcutMiktar) 
            : base($"Yetersiz stok. Gerekli: {gerekliMiktar}, Mevcut: {mevcutMiktar}")
        {
            StokKartiId = stokKartiId;
            GerekliMiktar = gerekliMiktar;
            MevcutMiktar = mevcutMiktar;
        }

        public YetersizStokException(string message, int stokKartiId, int gerekliMiktar, int mevcutMiktar) 
            : base(message)
        {
            StokKartiId = stokKartiId;
            GerekliMiktar = gerekliMiktar;
            MevcutMiktar = mevcutMiktar;
        }
    }

    /// <summary>
    /// Exception thrown when validation fails
    /// </summary>
    public class ValidationException : StokTakipException
    {
        public Dictionary<string, string[]> ValidationErrors { get; }

        public ValidationException(string message) : base(message)
        {
            ValidationErrors = new Dictionary<string, string[]>();
        }

        public ValidationException(string message, Dictionary<string, string[]> validationErrors) : base(message)
        {
            ValidationErrors = validationErrors;
        }
    }

    /// <summary>
    /// Exception thrown when a database operation fails
    /// </summary>
    public class DatabaseOperationException : StokTakipException
    {
        public string? Operation { get; }

        public DatabaseOperationException(string message) : base(message)
        {
        }

        public DatabaseOperationException(string message, string operation) : base(message)
        {
            Operation = operation;
        }

        public DatabaseOperationException(string message, Exception innerException) : base(message, innerException)
        {
        }

        public DatabaseOperationException(string message, string operation, Exception innerException) 
            : base(message, innerException)
        {
            Operation = operation;
        }
    }

    /// <summary>
    /// Exception thrown when an irsaliye operation fails
    /// </summary>
    public class IrsaliyeException : StokTakipException
    {
        public int? IrsaliyeId { get; }

        public IrsaliyeException(string message) : base(message)
        {
        }

        public IrsaliyeException(string message, int irsaliyeId) : base(message)
        {
            IrsaliyeId = irsaliyeId;
        }
    }
}

