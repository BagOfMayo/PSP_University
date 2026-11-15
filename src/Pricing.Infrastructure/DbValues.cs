using System.Globalization;

namespace Pricing.Infrastructure;

public static class DbValues
{
    public static string FromDecimal(decimal value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static decimal ToDecimal(string text)
    {
        return decimal.Parse(text, CultureInfo.InvariantCulture);
    }

    public static string FromDate(DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    public static DateOnly ToDate(string text)
    {
        return DateOnly.ParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
