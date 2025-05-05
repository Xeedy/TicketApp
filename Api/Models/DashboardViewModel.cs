namespace Application.Api.Models
{
    public class TicketDashboardViewModel
    {
        public bool IsRedeemed { get; set; }
        public DateTime IssuedAt { get; set; }
        public DateTime? RedeemedAt { get; set; }
    }

    public class DashboardViewModel
    {
        public string OrderNumber { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int TicketCount { get; set; }
        public DateTime RegistrationDate { get; set; }
        public DateTime? RedemptionDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<TicketDashboardViewModel> Tickets { get; set; } = new();
    }
}
