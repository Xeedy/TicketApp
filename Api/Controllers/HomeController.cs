using Application.Api.Models;
using Application.Infastructure.Database;
using Microsoft.AspNetCore.Mvc;

namespace Application.Api.Controllers;

public class HomeController(DatabaseContext context, ILogger<HomeController> logger) : Controller
{
    [HttpGet("")]
    [HttpGet("index")]
    public IActionResult Index()
    {
        var allEvents = context.Events
        .Where(e => e.EndDate >= DateTime.Now) // Filter out past events
        .OrderBy(e => e.StartDate) // Optional: Sort by start date
        .ToList();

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
            EndDate = e.EndDate
        }).ToList();


        return View("Index", eventViewModels);
    }



    //public IActionResult Index() =>
     //   View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View("Error");



}