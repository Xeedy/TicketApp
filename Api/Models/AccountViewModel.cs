namespace Application.Api.Models;

public record AccountViewModel
{
    public string Nickname { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    public string Surname { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string? ProfileImageUrl { get; init; }
}
