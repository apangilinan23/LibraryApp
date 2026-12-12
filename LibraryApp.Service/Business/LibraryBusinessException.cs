namespace LibraryApp.Service.Business;

public enum BusinessErrorKind
{
    InvalidInput,
    NotFound,
    Conflict
}

public sealed class LibraryBusinessException : Exception
{
    public BusinessErrorKind Kind { get; }

    private LibraryBusinessException(BusinessErrorKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public static LibraryBusinessException Invalid(string message) => new(BusinessErrorKind.InvalidInput, message);
    public static LibraryBusinessException Missing(string entity) => new(BusinessErrorKind.NotFound, $"{entity} was not found.");
    public static LibraryBusinessException Conflict(string message, Exception? innerException = null) => new(BusinessErrorKind.Conflict, message, innerException);
}
