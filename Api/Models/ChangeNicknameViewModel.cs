namespace Application.Api.Models
{
    public record ChangeNicknameViewModel
    {
        public string Nickname { get; init; } = string.Empty;
    }
}
