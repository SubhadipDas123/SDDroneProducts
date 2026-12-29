namespace DroneProductsApi.Models
{
    /// <summary>
    /// Represents an API key / value pair used by payment integrations.
    /// </summary>
    public class PaymentApiKey
    {
        public int Id { get; set; }

        /// <summary>
        /// The name of the key, e.g. "PublishableKey", "SecretKey", "WebhookSecret".
        /// </summary>
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
    }
}
