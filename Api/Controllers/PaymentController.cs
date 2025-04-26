using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using QRCoder;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using System.Security.Claims;

namespace Application.Controllers
{
    public class CheckoutController : Controller
    {
        private readonly DatabaseContext _context;
        private readonly byte[] _hmacKey;
        private readonly string _host;

        #region Base
        public CheckoutController(DatabaseContext context, IConfiguration config)
        {
            _context = context;
            StripeConfiguration.ApiKey = "sk_test_51RBgcbQSBzIJAAJ7JEO3oBnla02xrzNoVBhBnuP562iTFUK5lWLbayKlKK4gYYDufP4sKp8KgyBQt3h8iaFOKsMY00i269v86w";

            var keyString = config.GetValue<string>("Ticket:HmacKey")
                             ?? throw new InvalidOperationException("HMAC key není nastaven v appsettings.json!");
            _hmacKey = Encoding.UTF8.GetBytes(keyString);

            _host = config.GetValue<string>("Ticket:Host")
                ?? $"{Request.Scheme}://{Request.Host}";
        }

        #endregion

        #region Checkout Session

        [HttpPost]
        public IActionResult CreateCheckoutSession(
            decimal ticketPrice,
            int ticketCount,
            Guid eventId,
            string eventName,
            string eventStartDate,
            string eventEndDate,
            string eventLocation,
            decimal serviceFee)
        {
            if (ticketCount < 1)
                return BadRequest("Počet lístků musí být alespoň 1.");

            var ev = _context.Events.Find(eventId);
            if (ev == null)
                return BadRequest("Událost nenalezena.");

            if (ev.RegistrationType == "Limited" && ev.SeatsType == "Exact")
            {
                int available = (ev.ExactSeats ?? 0) - ev.RegisteredCount;
                if (ticketCount > available)
                    return BadRequest($"Není k dispozici dostatek lístků. Dostupno: {available}.");
            }

            serviceFee = 26.5m;

            var successUrl = $"{_host}{Url.Action("Success", "Checkout")}?session_id={{CHECKOUT_SESSION_ID}}";
            var cancelUrl = $"{_host}{Url.Action("Cancel", "Checkout")}";

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
                {
                    new()
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmountDecimal = ticketPrice * 100,
                            Currency          = "czk",
                            ProductData       = new()
                            {
                                Name = eventName
                            }
                        },
                        Quantity = ticketCount
                    },
                    new()
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmountDecimal = serviceFee * 100,
                            Currency          = "czk",
                            ProductData       = new()
                            {
                                Name = "Poplatek za zpracování transakce"
                            }
                        },
                        Quantity = 1
                    }
                },
                Mode = "payment",
                SuccessUrl = successUrl,
                CancelUrl = cancelUrl,
                Metadata = new Dictionary<string, string>
                {
                    ["eventId"] = eventId.ToString(),
                    ["ticketCount"] = ticketCount.ToString(),
                    ["ticketPrice"] = ticketPrice.ToString("F2"),
                    ["eventName"] = eventName,
                    ["eventStartDate"] = eventStartDate,
                    ["eventEndDate"] = eventEndDate,
                    ["eventLocation"] = eventLocation,
                    ["serviceFee"] = serviceFee.ToString("F2")
                }
            };

            var session = new SessionService().Create(options);
            return Redirect(session.Url!);
        }

        #endregion

        #region Success

        [HttpGet]
        public async Task<IActionResult> Success(string session_id)
        {
            if (string.IsNullOrEmpty(session_id))
                return BadRequest("Neplatná session ID.");

            var service = new SessionService();
            var sopts = new SessionGetOptions { Expand = new List<string> { "customer_details" } };
            var session = await service.GetAsync(session_id, sopts);

            if (session.PaymentStatus != "paid")
                return BadRequest("Platba neproběhla.");

            if (!session.Metadata.TryGetValue("eventId", out var evStr)
             || !Guid.TryParse(evStr, out var eventId)
             || !session.Metadata.TryGetValue("ticketCount", out var tcStr)
             || !int.TryParse(tcStr, out var ticketCount))
            {
                return BadRequest("Chybná metadata.");
            }

            var userId = User.Identity?.IsAuthenticated == true
                       ? Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!)
                       : Guid.Empty;

            var reg = new Registration
            {
                EventId = eventId,
                UserId = userId,
                Email = session.CustomerDetails?.Email,
                RegistrationDate = DateTime.UtcNow
            };
            _context.Registrations.Add(reg);

            var ev = await _context.Events.FindAsync(eventId);
            if (ev!.RegistrationType == "Limited")
                ev.RegisteredCount += ticketCount;

            await _context.SaveChangesAsync();

            ViewBag.EventName = session.Metadata["eventName"];
            ViewBag.TicketCount = ticketCount;
            ViewBag.TicketPrice = session.Metadata["ticketPrice"];
            ViewBag.EventStartDate = session.Metadata["eventStartDate"];
            ViewBag.EventEndDate = session.Metadata["eventEndDate"];
            ViewBag.EventLocation = session.Metadata["eventLocation"];
            ViewBag.Email = session.CustomerDetails?.Email;
            ViewBag.ServiceFee = session.Metadata["serviceFee"];

            var qrImages = new List<string>();
            for (int i = 0; i < ticketCount; i++)
            {
                var ticket = new Ticket
                {
                    Id = Guid.NewGuid(),
                    RegistrationId = reg.Id,
                    IssuedAt = DateTime.UtcNow,
                    IsRedeemed = false
                };
                _context.Tickets.Add(ticket);
                await _context.SaveChangesAsync();

                var payload = new { t = ticket.Id, e = eventId, i = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
                var json = JsonConvert.SerializeObject(payload);
                using var hmac = new HMACSHA256(_hmacKey);
                var sigBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(json));
                var sig = Convert.ToBase64String(sigBytes);
                var signedObj = new { t = payload.t, e = payload.e, i = payload.i, s = sig };
                var signedJson = JsonConvert.SerializeObject(signedObj);
                var token = Convert.ToBase64String(Encoding.UTF8.GetBytes(signedJson));

                var link = $"{_host}{Url.Action("Redeem", "Ticket")}?token={Uri.EscapeDataString(token)}";

                using var qrGen = new QRCodeGenerator();
                var qrData = qrGen.CreateQrCode(link, QRCodeGenerator.ECCLevel.Q);
                var pngQr = new PngByteQRCode(qrData);
                var qrBytes = pngQr.GetGraphic(20);

                qrImages.Add(Convert.ToBase64String(qrBytes));
            }

            await SendEmailAsync(
                ViewBag.Email!,
                "Vaše vstupenky",
                GeneratePdf(
                    ViewBag.EventName,
                    ViewBag.TicketCount,
                    decimal.Parse(ViewBag.TicketPrice),
                    ViewBag.EventLocation,
                    ViewBag.EventStartDate,
                    ViewBag.EventEndDate,
                    ViewBag.ServiceFee),
                "PotvrzeniObjednavky.pdf",
                qrImages
            );

            return View();
        }

        #endregion

        #region Send Email

        private async Task SendEmailAsync(
            string recipientEmail,
            string subject,
            byte[] pdfAttachment,
            string pdfFileName,
            List<string> qrBase64Images)
        {
            var settings = new
            {
                Sender = "loraxquack@gmail.com",
                SmtpServer = "smtp.gmail.com",
                Port = 587,
                Username = "loraxquack@gmail.com",
                Password = "pxdu toxa ikya lbis"
            };

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("Lorax Quack", settings.Sender));
            email.To.Add(new MailboxAddress("", recipientEmail));
            email.Subject = subject;

            var sb = new StringBuilder();
            sb.Append($"<div style='font-family: Arial, sans-serif; line-height: 1.6; color: #333;'>");
            sb.Append($"<h2 style='color: #4CAF50;'>Děkujeme za vaši objednávku!</h2>");
            sb.Append($"<p>Vážený zákazníku,</p>");
            sb.Append($"<p>Děkujeme za vaši objednávku na akci: <strong>{ViewBag.EventName}</strong>.</p>");
            sb.Append($"<ul style='list-style-type: none; padding: 0;'>");
            sb.Append($"<li><strong>Počet lístků:</strong> {ViewBag.TicketCount}</li>");
            sb.Append($"<li><strong>Cena celkem:</strong> {(decimal.Parse(ViewBag.TicketPrice) * (int)ViewBag.TicketCount) + decimal.Parse(ViewBag.ServiceFee)} Kč</li>");
            sb.Append($"<li><strong>Místo konání:</strong> {ViewBag.EventLocation}</li>");
            sb.Append($"<li><strong>Datum a čas:</strong> {DateTime.Parse(ViewBag.EventStartDate).ToString("dd.MM.yyyy HH:mm")} - {DateTime.Parse(ViewBag.EventEndDate).ToString("dd.MM.yyyy HH:mm")}</li>");
            sb.Append("</ul><p>S pozdravem,<br/>Tým Lorax Quack</p></div>");

            foreach (var img in qrBase64Images)
                sb.Append($"<div><img style='margin:10px; max-width:200px;' src='data:image/png;base64,{img}' /></div>");

            var builder = new BodyBuilder { HtmlBody = sb.ToString() };
            builder.Attachments.Add(pdfFileName, pdfAttachment, ContentType.Parse("application/pdf"));
            email.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(settings.SmtpServer, settings.Port, SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(settings.Username, settings.Password);
            await smtp.SendAsync(email);
            await smtp.DisconnectAsync(true);
        }

        #endregion

        #region PDF Generation

        private byte[] GeneratePdf(
            string eventName,
            int ticketCount,
            decimal ticketPrice,
            string eventLocation,
            string eventStartDate,
            string eventEndDate,
            string serviceFee)
        {
            var fmtStart = DateTime.Parse(eventStartDate).ToString("dd.MM.yyyy HH:mm");
            var fmtEnd = DateTime.Parse(eventEndDate).ToString("dd.MM.yyyy HH:mm");
            var issue = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

            using var ms = new MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var document = new Document(pdf);

            var fontPath = Path.Combine("wwwroot", "font", "Arial.ttf");
            var font = iText.IO.Font.FontProgramFactory.CreateFont(fontPath);
            var pdfFont = iText.Kernel.Font.PdfFontFactory.CreateFont(font, iText.IO.Font.PdfEncodings.IDENTITY_H);
            document.SetFont(pdfFont);

            document.Add(new Paragraph("Daňový doklad - toto není vstupenka").SetFontSize(16).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER).SetMarginBottom(20));
            document.Add(new Paragraph($"Objednávka #{Guid.NewGuid()}\nVystaveno: {issue}\nZaplaceno: {issue}").SetFontSize(12).SetMarginBottom(20));
            document.Add(new LineSeparator(new iText.Kernel.Pdf.Canvas.Draw.SolidLine()).SetMarginBottom(20));
            document.Add(new Paragraph($"Akce: {eventName}\nDatum: {fmtStart} - {fmtEnd}\nMísto: {eventLocation}\nPočet lístků: {ticketCount}\nCena: {ticketPrice} Kč").SetFontSize(12).SetMarginBottom(20));
            document.Add(new Paragraph($"Servisní poplatek: {serviceFee} Kč\nCelkem: {(ticketCount * ticketPrice) + decimal.Parse(serviceFee)} Kč").SetFontSize(14).SetTextAlignment(iText.Layout.Properties.TextAlignment.RIGHT).SetMarginBottom(20));
            document.Add(new Paragraph("Děkujeme za Váš nákup na Lorax").SetFontSize(12).SetTextAlignment(iText.Layout.Properties.TextAlignment.CENTER).SetMarginTop(20));
            document.Close();

            return ms.ToArray();
        }

        #endregion
    }
}
