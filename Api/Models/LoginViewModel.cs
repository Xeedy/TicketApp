using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace Application.Api.Models;

public record LoginViewModel
{
    [Required(ErrorMessage = "Emailová adresa je povinná.")]
    [EmailAddress(ErrorMessage = "Neplatný formát emailu.")]
    [Display(Name = "Emailová adresa")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Heslo je povinné.")]
    [DataType(DataType.Password)]
    [Display(Name = "Heslo")]
    public string Password { get; init; } = string.Empty;

    public string? ReturnUrl { get; init; }

    public string Message { get; init; } = string.Empty;
}