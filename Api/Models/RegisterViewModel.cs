using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Application.Api.Models;

public record RegisterViewModel
{
    [Required(ErrorMessage = "Emailová adresa je povinná.")]
    [EmailAddress(ErrorMessage = "Neplatný formát emailu.")]
    [MaxLength(512, ErrorMessage = "Email nesmí být delší než 512 znaků.")]
    [Display(Name = "Email Address")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Přezdívka je povinná.")]
    [MinLength(3, ErrorMessage = "Přezdívka musí mít alespoň 3 znaky.")]
    [MaxLength(20, ErrorMessage = "Přezdívka nesmí být delší než 20 znaků.")]
    [Display(Name = "Nickname")]
    public string Nickname { get; init; } = string.Empty;

    [Required(ErrorMessage = "Křestní jméno je povinné.")]
    [MaxLength(20, ErrorMessage = "Křestní jméno nesmí být delší než 20 znaků.")]
    [Display(Name = "Name")]
    public string Name { get; init; } = string.Empty;

    [Required(ErrorMessage = "Příjmení je povinné.")]
    [MaxLength(30, ErrorMessage = "Příjmení nesmí být delší než 30 znaků.")]
    [Display(Name = "Surname")]
    public string Surname { get; init; } = string.Empty;

    [Required(ErrorMessage = "Heslo je povinné.")]
    [DataType(DataType.Password)]
    [MaxLength(256, ErrorMessage = "Heslo je příliš dlouhé.")]
    [Display(Name = "Password")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "Je nutné heslo zopakovat.")]
    [DataType(DataType.Password)]
    [Compare("Password", ErrorMessage = "Hesla se neshodují.")]
    [Display(Name = "Password repeat")]
    public string PasswordRepeat { get; init; } = string.Empty;

    [Display(Name = "Profilový obrázek")]
    [DataType(DataType.Upload)]
    public IFormFile? ProfileImage { get; init; }

    public string Message { get; init; } = string.Empty;
}
