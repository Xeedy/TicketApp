using Microsoft.AspNetCore.Http;

namespace Application.Api.Models
{
    public record ChangeProfileImageViewModel
    {
        public IFormFile? ProfileImage { get; init; }
    }
}
