using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.Api.Models;

public record RegisterViewModel
{
    [Required]
    [EmailAddress]
    [MaxLength(512)]
    [Display(Name = "Email Address")]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MaxLength(256)]
    [Display(Name = "Nickname")]
    public string Nickname { get; init; } = string.Empty;

    [Required]
    [MaxLength(256)]
    [Display(Name = "Name")]
    public string Name { get; init; } = string.Empty;

    [Required]
    [MaxLength(256)]
    [Display(Name = "Surname")]
    public string Surname { get; init; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [MaxLength(256)]
    [Display(Name = "Password")]
    public string Password { get; init; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [MaxLength(256)]
    [Display(Name = "Password repeat")]
    public string PasswordRepeat { get; init; } = string.Empty;

    [Display(Name = "Profile Image")]
    [DataType(DataType.Upload)]
    public IFormFile? ProfileImage { get; init; }

    public string Message { get; init; } = string.Empty;
}
