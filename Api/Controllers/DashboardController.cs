using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Application.Infastructure.Database;
using Application.Api.Models;

namespace Application.Api.Controllers
{
    public class DashboardController(DatabaseContext context) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(Guid eventId)
        {
            var currentEvent = await context.Events.FirstOrDefaultAsync(e => e.Id == eventId);
            if (currentEvent == null)
            {
                return NotFound();
            }

            var soldTickets = await context.Tickets.CountAsync(t => t.Registration.EventId == eventId);

            int unsoldTickets = 0;
            if (currentEvent.ExactSeats.HasValue)
            {
                unsoldTickets = currentEvent.ExactSeats.Value - soldTickets;
            }

            var scannedTickets = await context.Tickets.CountAsync(t => t.Registration.EventId == eventId && t.IsRedeemed);
            var unscannedTickets = soldTickets - scannedTickets;

            var orders = await context.Registrations
                .Where(r => r.EventId == eventId)
                .Include(r => r.Tickets)
                .Select(r => new DashboardViewModel
                {
                    OrderNumber = r.OrderNumber,
                    Email = r.Email!,
                    TicketCount = r.Tickets.Count,
                    RegistrationDate = r.RegistrationDate,
                    RedemptionDate = r.Tickets
                                        .Where(t => t.IsRedeemed)
                                        .Select(t => t.RedeemedAt)
                                        .FirstOrDefault(),
                    Status = r.Tickets.All(t => t.IsRedeemed) ? "Redeemed" : "Pending",
                    Tickets = r.Tickets.Select(t => new TicketDashboardViewModel
                    {
                        IsRedeemed = t.IsRedeemed,
                        IssuedAt = t.IssuedAt,
                        RedeemedAt = t.RedeemedAt
                    }).ToList()
                })
                .ToListAsync();

            ViewBag.SoldTickets = soldTickets;
            ViewBag.UnsoldTickets = unsoldTickets;
            ViewBag.ScannedTickets = scannedTickets;
            ViewBag.UnscannedTickets = unscannedTickets;
            ViewBag.TicketPrice = currentEvent.Price;
            ViewBag.EventId = eventId;

            return View("Index", orders);
        }


    }
}
