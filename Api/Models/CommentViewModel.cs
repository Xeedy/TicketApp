using System.ComponentModel.DataAnnotations;

namespace Application.Api.Models
{
    public class CommentViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Comment content is required.")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        [Required(ErrorMessage = "An event must be specified.")]
        public Guid EventId { get; set; }

        [Required(ErrorMessage = "User information is required.")]
        public Guid UserId { get; set; }

        public string NickName { get; set; } = string.Empty;
    }
}
