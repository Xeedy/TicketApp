using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Application.Infastructure.Database;

namespace Application.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly DatabaseContext _context;

        public CheckoutController(DatabaseContext context)
        {
            _context = context;
            StripeConfiguration.ApiKey = "sk_test_51RBgcbQSBzIJAAJ7JEO3oBnla02xrzNoVBhBnuP562iTFUK5lWLbayKlKK4gYYDufP4sKp8KgyBQt3h8iaFOKsMY00i269v86w";
        }

        [HttpPost]
        public IActionResult CreateCheckoutSession(decimal ticketPrice, int ticketCount, Guid eventId, string eventName)
        {
            if (ticketCount < 1)
            {
                return BadRequest("Počet lístků musí být alespoň 1.");
            }

            var eventEntity = _context.Events.Find(eventId);
            if (eventEntity == null)
            {
                return BadRequest("Událost nenalezena.");
            }
            if (eventEntity.RegistrationType == "Limited" && eventEntity.SeatsType == "Exact")
            {
                int availableTickets = (eventEntity.ExactSeats ?? 0) - eventEntity.RegisteredCount;
                if (ticketCount > availableTickets)
                {
                    return BadRequest($"Není k dispozici dostatek lístků. Dostupno: {availableTickets}.");
                }
            }

            var domain = "https://ap8vt-team-lorax.azurewebsites.net";
            //prepnuti na testovani na localhostu, jelikoz to nepresmeruje na azur stranku :D
            //var domain = "https://localhost:7128";

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmountDecimal = ticketPrice * 100,
                            Currency = "czk",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = eventName
                            }
                        },
                        Quantity = ticketCount,
                    }
                },
                Mode = "payment",
                SuccessUrl = domain + Url.Action("Success", "Checkout") + "?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = domain + Url.Action("Cancel", "Checkout"),
                Metadata = new Dictionary<string, string>
                {
                    { "eventId", eventId.ToString() },
                    { "ticketCount", ticketCount.ToString() }
                }
            };

            var service = new SessionService();
            Session session = service.Create(options);

            return Redirect(session.Url);
        }

        [HttpGet]
        public async Task<IActionResult> Success(string session_id)
        {
            if (string.IsNullOrEmpty(session_id))
            {
                return BadRequest("Neplatná session ID.");
            }

            var service = new SessionService();
            var getOptions = new SessionGetOptions
            {
                Expand = new List<string> { "customer_details" }
            };

            Session session = await service.GetAsync(session_id, getOptions);

            if (session.PaymentStatus != "paid")
            {
                return BadRequest("Platba nebyla úspěšná.");
            }

            if (!session.Metadata.TryGetValue("eventId", out var eventIdStr) ||
                !Guid.TryParse(eventIdStr, out var eventId) ||
                !session.Metadata.TryGetValue("ticketCount", out var ticketCountStr) ||
                !int.TryParse(ticketCountStr, out var ticketCount))
            {
                return BadRequest("Neplatná data platby.");
            }

            var eventEntity = await _context.Events.FindAsync(eventId);
            if (eventEntity == null)
            {
                return NotFound("Událost nenalezena.");
            }

            if (eventEntity.RegistrationType == "Limited" && eventEntity.SeatsType == "Exact")
            {
                int availableTickets = (eventEntity.ExactSeats ?? 0) - eventEntity.RegisteredCount;
                if (ticketCount > availableTickets)
                {
                    return BadRequest($"Není k dispozici dostatek lístků. Dostupno: {availableTickets}.");
                }

                eventEntity.RegisteredCount += ticketCount;
            }
            else if (eventEntity.RegistrationType == "Limited" && eventEntity.SeatsType == "Infinity")
            {
                eventEntity.RegisteredCount += ticketCount;
            }

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.Events.Any(e => e.Id == eventId))
                {
                    return NotFound("Událost nenalezena.");
                }
                throw;
            }

            ViewBag.Email = session.CustomerDetails?.Email ?? "Neznámý email";
            return View();
        }


        [HttpGet]
        public IActionResult Cancel()
        {
            return View();
        }
    }
}