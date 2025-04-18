using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;
using Microsoft.EntityFrameworkCore;
using Application.Infastructure.Database;
using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;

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
        public IActionResult CreateCheckoutSession(decimal ticketPrice, int ticketCount, Guid eventId, string eventName, string eventStartDate, string eventEndDate, string eventLocation)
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

            var domain = "https://localhost:7128";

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
                    { "ticketCount", ticketCount.ToString() },
                    { "ticketPrice", ticketPrice.ToString("F2") },
                    { "eventName", eventName },
                    { "eventStartDate", eventStartDate },
                    { "eventEndDate", eventEndDate },
                    { "eventLocation", eventLocation }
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

            ViewBag.EventName = session.Metadata["eventName"];
            ViewBag.TicketCount = ticketCount;
            ViewBag.TicketPrice = session.Metadata["ticketPrice"];
            ViewBag.EventStartDate = session.Metadata["eventStartDate"];
            ViewBag.EventEndDate = session.Metadata["eventEndDate"];
            ViewBag.EventLocation = session.Metadata["eventLocation"];
            ViewBag.Email = session.CustomerDetails?.Email ?? "Neznámý email";

            // Odeslání e-mailu
            var recipientEmail = session.CustomerDetails?.Email;
            if (!string.IsNullOrEmpty(recipientEmail))
            {
                var subject = "Potvrzení objednávky";
                var messageBody = $@"
                    Děkujeme za vaši objednávku na akci {ViewBag.EventName}.
                    Počet lístků: {ViewBag.TicketCount}.
                    Cena celkem: {decimal.Parse(ViewBag.TicketPrice) * ticketCount} Kč.
                    Místo konání: {ViewBag.EventLocation}.
                    Datum a čas: {ViewBag.EventStartDate} - {ViewBag.EventEndDate}.
                ";
                await SendEmailAsync(recipientEmail, subject, messageBody);
            }

            return View();
        }

        [HttpGet]
        public IActionResult Cancel()
        {
            return View();
        }

        private async Task SendEmailAsync(string recipientEmail, string subject, string messageBody)
        {
            var emailSettings = new
            {
                Sender = "loraxquack@gmail.com",
                SmtpServer = "smtp.gmail.com",
                Port = 587,
                Username = "loraxquack@gmail.com",
                Password = "pxdu toxa ikya lbis" // Použijte svůj App Password
            };

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("Lorax Quack", emailSettings.Sender));
            email.To.Add(new MailboxAddress("", recipientEmail));
            email.Subject = subject;

            // Formátování datumu a času
            var formattedStartDate = DateTime.Parse(ViewBag.EventStartDate).ToString("dd.MM.yyyy HH:mm");
            var formattedEndDate = DateTime.Parse(ViewBag.EventEndDate).ToString("dd.MM.yyyy HH:mm");

            // HTML šablona pro e-mail
            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
            <div style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>
                <h2 style='color: #4CAF50;'>Děkujeme za vaši objednávku!</h2>
                <p>Vážený zákazníku,</p>
                <p>Děkujeme za vaši objednávku na akci: <strong>{ViewBag.EventName}</strong>.</p>
                <ul style='list-style-type: none; padding: 0;'>
                    <li><strong>Počet lístků:</strong> {ViewBag.TicketCount}</li>
                    <li><strong>Cena za lístek:</strong> {ViewBag.TicketPrice} Kč</li>
                    <li><strong>Cena celkem:</strong> {decimal.Parse(ViewBag.TicketPrice) * (int)ViewBag.TicketCount} Kč</li>
                    <li><strong>Místo konání:</strong> {ViewBag.EventLocation}</li>
                    <li><strong>Datum a čas:</strong> {formattedStartDate} - {formattedEndDate}</li>
                </ul>
                <p>Pokud máte jakékoliv dotazy, neváhejte nás kontaktovat.</p>
                <p>S pozdravem,<br/>Tým Lorax</p>
            </div>"
            };
            email.Body = bodyBuilder.ToMessageBody();

            using var smtp = new MailKit.Net.Smtp.SmtpClient();
            try
            {
                await smtp.ConnectAsync(emailSettings.SmtpServer, emailSettings.Port, SecureSocketOptions.StartTls);
                await smtp.AuthenticateAsync(emailSettings.Username, emailSettings.Password);
                await smtp.SendAsync(email);
            }
            finally
            {
                await smtp.DisconnectAsync(true);
            }
        }
    }
}
