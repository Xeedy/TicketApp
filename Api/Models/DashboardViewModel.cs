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

    // Nový viewmodel pro celou dashboard stránku, který zahrnuje souhrnné statistiky a seznam objednávek
    public class DashboardPageViewModel
    {
        public int SoldTickets { get; set; }
        public int UnsoldTickets { get; set; }
        public int ScannedTickets { get; set; }
        public int UnscannedTickets { get; set; }
        public List<DashboardViewModel> Orders { get; set; } = new();
    }
}
