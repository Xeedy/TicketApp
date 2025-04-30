using Application.Api.Models;
using Application.Infastructure.Database;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Application.Api.Controllers;

public class HomeController(DatabaseContext context, ILogger<HomeController> logger) : Controller
{
    #region Index

    [HttpGet("")]
    [HttpGet("index")]
    public IActionResult Index(string? searchQuery)
    {
        var eventsQuery = context.Events
            .Include(e => e.User)
            .Where(e => e.EndDate >= DateTime.UtcNow)
            .OrderBy(e => e.StartDate)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            searchQuery = searchQuery.ToLower();
            eventsQuery = eventsQuery.Where(e =>
                e.Name.ToLower().Contains(searchQuery) ||
                e.Description.ToLower().Contains(searchQuery) ||
                (e.Tags != null && e.Tags.ToLower().Contains(searchQuery))
            );
        }

        var allEvents = eventsQuery.ToList();

        var eventViewModels = allEvents.Select(e => new EventViewModel
        {
            Id = e.Id,
            UserId = e.UserId,
            Name = e.Name,
            Description = e.Description,
            City = e.City,
            Address = e.Address,
            ZipCode = e.ZipCode,
            StartDate = e.StartDate,
            EndDate = e.EndDate,
            Tags = e.Tags,
            NickName = e.User != null ? e.User.Nickname : "Neznámý uživatel"
        }).ToList();

        return View("Index", eventViewModels);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("Error");

    #endregion
}