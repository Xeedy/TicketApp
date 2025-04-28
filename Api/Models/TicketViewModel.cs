public class TicketViewModel
{
    public Guid Id { get; set; }
    public string EventName { get; set; } = null!;
    public DateTime EventDate { get; set; }
    public bool IsRedeemed { get; set; }
    public string Status { get; set; } = null!;
    public string RedeemUrl { get; set; } = null!;
    public string QrCodeBase64 { get; set; } = null!;
}
