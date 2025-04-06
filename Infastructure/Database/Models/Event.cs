using System.ComponentModel.DataAnnotations.Schema;

namespace Application.Infastructure.Database.Models;

public class Event
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public required DateTime StartDate { get; set; }
    public required DateTime EndDate { get; set; }
    public required string City { get; set; }
    public required string Address { get; set; }
    public required string ZipCode { get; set; }
    public string? Tags { get; set; }
    public Guid UserId { get; set; }
    [ForeignKey("UserId")]
    public required UserDo User { get; set; }
    public byte[]? ImageData { get; set; }
    public string? ImageMimeType { get; set; }
    public string RegistrationType { get; set; } = "Free";
    public string? SeatsType { get; set; }
    public int? ExactSeats { get; set; }
    public int? SeatsRangeMin { get; set; }
    public int? SeatsRangeMax { get; set; }
    public int RegisteredCount { get; set; } = 0;

    public string? Latitude { get; set; }
    public string? Longitude { get; set; }

}
