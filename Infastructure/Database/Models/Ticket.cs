namespace Application.Infastructure.Database.Models
{
    public class Ticket
    {
        public Guid Id { get; set; }

        public Guid RegistrationId { get; set; }
        public Registration Registration { get; set; } = null!;

        public bool IsRedeemed { get; set; } = false;
        public DateTime? RedeemedAt { get; set; }

        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;

        // ← NEW: store the Base64‐encoded signed token
        public string Token { get; set; } = null!;

        public string QrCodeBase64 { get; set; } = null!;
    }
}
