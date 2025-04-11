using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Application.Api.Models
{
    public class EventViewModel
    {
        public Guid Id { get; set; }

        [Required(ErrorMessage = "Název události je povinný.")]
        [MinLength(1, ErrorMessage = "Název musí obsahovat minimálně 1 znak.")]
        [MaxLength(110, ErrorMessage = "Název nesmí být delší než 110 znaků.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Popis události je povinný.")]
        [MinLength(10, ErrorMessage = "Popis musí obsahovat minimálně 10 znaků.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Datum zahájení je povinné.")]
        public DateTime StartDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Datum ukončení je povinné.")]
        public DateTime EndDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Město je povinné.")]
        [MinLength(2, ErrorMessage = "Město musí obsahovat minimálně 2 znaky.")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adresa je povinná.")]
        [RegularExpression(@"^[\p{L}0-9\s.,\/-]+$", ErrorMessage = "Adresa musí obsahovat pouze písmena, čísla, čárky, mezery, lomítka nebo pomlčky.")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "PSČ je povinné.")]
        [RegularExpression(@"^\d{3} ?\d{2}$", ErrorMessage = "PSČ musí být ve formátu 12345 nebo 123 45.")]
        public string ZipCode { get; set; } = string.Empty;

        [RegularExpression(@"^\s*[\p{L}0-9]+(?:\s+[\p{L}0-9]+)?(?:\s*,\s*[\p{L}0-9]+(?:\s+[\p{L}0-9]+)?)*\s*$",
            ErrorMessage = "Klíčová slova musí být oddělena čárkou, mohou obsahovat maximálně dvě slova a nesmí obsahovat speciální znaky.")]
        public string? Tags { get; set; }

        public Guid UserId { get; set; }
        public string NickName { get; set; } = string.Empty;
        public List<CommentViewModel> Comments { get; set; } = new List<CommentViewModel>();

        [ValidateNever]
        public CommentViewModel NewComment { get; set; } = new CommentViewModel();

        [Display(Name = "Obrázek události")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Registrace")]
        public string RegistrationType { get; set; } = "Free";

        [Display(Name = "Typ rezervace")]
        public string? SeatsType { get; set; }

        [Display(Name = "Počet míst (přesně)")]
        public int? ExactSeats { get; set; }

        public int? RegisteredCount { get; set; }

        public bool IsUserRegistered { get; set; }

        public string? Latitude { get; set; }
        public string? Longitude { get; set; }
        public double Distance { get; set; }

        [ModelBinder(BinderType = typeof(FlexibleDecimalModelBinder))]
        [Range(1.0, (double)decimal.MaxValue, ErrorMessage = "Cena musí být větší / rovna 1.")]
        public decimal? Price { get; set; }
    }
}
