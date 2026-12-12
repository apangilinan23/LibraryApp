namespace LibraryApp.Service.Business;

internal static class BusinessValidation
{
    public static string RequiredText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > 200)
            throw LibraryBusinessException.Invalid($"{name} is required and must contain at most 200 characters.");
        return value.Trim();
    }

    public static DateTime RequiredTime(DateTime? value, string name) =>
        value ?? throw LibraryBusinessException.Invalid($"{name} is required.");

    public static void PositiveId(int id)
    {
        if (id <= 0) throw LibraryBusinessException.Invalid("ID must be positive.");
    }

    public static void ValidLimit(int limit)
    {
        if (limit is < 1 or > 100) throw LibraryBusinessException.Invalid("Limit must be between 1 and 100.");
    }
}
