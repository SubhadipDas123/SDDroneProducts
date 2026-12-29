namespace DroneProductsApi.Models
{
    public class PaymentResponse
    {
        public bool Success { get; set; }
        public bool IsSuccess { get; set; }
        public string PaymentIntentId { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
    }
}