using System.ComponentModel.DataAnnotations.Schema;

namespace Application.Infastructure.Database.Models
{
    public class Registration
    {
        public Guid Id { get; set; }
        public Guid EventId { get; set; }
        public Guid? UserId { get; set; }
        public string? Email { get; set; }
        public DateTime RegistrationDate { get; set; }
        public string OrderNumber { get; set; } = string.Empty;
        [ForeignKey("EventId")]
        public Event Event { get; set; } = null!;
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
