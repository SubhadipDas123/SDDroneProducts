using System.Globalization;

namespace DroneProductsApi
{
    /// <summary>
    /// Formats prices in the store's canonical currency: US dollars ($),
    /// regardless of the machine's current culture (this box is set to India,
    /// so ToString("C") renders rupee amounts like "&#x20B9;759.00").
    /// </summary>
    public static class PriceFormat
    {
        private static readonly CultureInfo UsdCulture =
            CultureInfo.GetCultureInfo("en-US");

        public static string Usd(decimal amount) => amount.ToString("C", UsdCulture);
        public static string Usd(decimal? amount) => (amount ?? 0m).ToString("C", UsdCulture);
    }
}