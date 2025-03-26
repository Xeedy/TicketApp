using System.ComponentModel.DataAnnotations.Schema;

namespace Application.Infastructure.Database.Models
{
    public class Comment
    {
        public Guid Id { get; set; }
        public required string Content { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public Guid EventId { get; set; }
        [ForeignKey("EventId")]
        public required Event Event { get; set; }
        public Guid UserId { get; set; }
        [ForeignKey("UserId")]
        public required UserDo User { get; set; }
    }
}
