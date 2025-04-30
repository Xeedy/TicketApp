using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Security.Cryptography;
using Application.Infastructure.Database;
using System.Security.Claims;

namespace Application.Controllers
{
    [Authorize]
    public class TicketController : Controller
    {
        private readonly DatabaseContext _db;
        private readonly byte[] _hmacKey;
        private readonly ILogger<TicketController> _logger;

        public TicketController(
            DatabaseContext db,
            IConfiguration cfg,
            ILogger<TicketController> logger)
        {
            _db = db;
            _logger = logger;

            var key = cfg.GetValue<string>("Ticket:HmacKey")
                      ?? throw new InvalidOperationException("HMAC key chybí!");
            _hmacKey = Encoding.UTF8.GetBytes(key);
        }

        #region Index

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userIdStr = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdStr, out var currentUserId))
                return Challenge(
                    new AuthenticationProperties { RedirectUri = Url.Action("Index", "Ticket") },
                    CookieAuthenticationDefaults.AuthenticationScheme);

            var now = DateTime.UtcNow;

            var tickets = await _db.Tickets
                .Include(t => t.Registration)
                   .ThenInclude(r => r.Event)
                .Where(t => t.Registration.UserId == currentUserId)
                .Select(t => new TicketViewModel
                {
                    Id = t.Id,
                    EventName = t.Registration.Event.Name,
                    EventDate = t.Registration.Event.EndDate,
                    IsRedeemed = t.IsRedeemed,
                    RedeemUrl = Url.Action(
                                      "Redeem", "Ticket",
                                      new { token = t.Token },
                                      Request.Scheme,
                                      Request.Host.ToString())!,
                    QrCodeBase64 = t.QrCodeBase64,

                    Status = t.IsRedeemed
                        ? "Redeemed"
                        : t.Registration.Event.EndDate < now
                            ? "Expired"
                            : "Pending"
                })
                .ToListAsync();

            return View("Index", tickets);
        }

        #endregion

        #region Redeem

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Redeem(string token)
        {
            var returnUrl = Url.Action("Redeem", "Ticket", new { token })!;

            if (!User.Identity?.IsAuthenticated ?? true)
            {
                _logger.LogWarning("Unauthenticated; issuing Challenge to login");
                return Challenge(
                    new AuthenticationProperties { RedirectUri = returnUrl },
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }

            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(token))
            {
                _logger.LogWarning("Token is empty");
                errors.Add("Token je prázdný.");
                ViewBag.Errors = errors;
                return View("Error");
            }

            string signedJson;
            try
            {
                signedJson = Encoding.UTF8.GetString(Convert.FromBase64String(token));
                _logger.LogDebug("signedJson: {json}", signedJson);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Invalid Base64 token");
                errors.Add("Neplatný token (Base64).");
                ViewBag.Errors = errors;
                return View("Error");
            }

            var template = new { t = Guid.Empty, e = Guid.Empty, i = 0L, s = "" };
            var signed = JsonConvert.DeserializeAnonymousType(signedJson, template);
            if (signed == null)
            {
                _logger.LogWarning("Signed JSON deserialization failed");
                errors.Add("Neplatný formát dat.");
                ViewBag.Errors = errors;
                return View("Error");
            }

            var payload = new { t = signed.t, e = signed.e, i = signed.i };
            var payloadJson = JsonConvert.SerializeObject(payload);
            using var hmac = new HMACSHA256(_hmacKey);
            var expectedSig = Convert.ToBase64String(
                hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadJson)));
            if (signed.s != expectedSig)
            {
                _logger.LogWarning("HMAC mismatch; expected {exp} got {got}", expectedSig, signed.s);
                errors.Add("Podpis nesouhlasí.");
                ViewBag.Errors = errors;
                return View("Error");
            }

            var ticket = await _db.Tickets
                .Include(t => t.Registration)
                   .ThenInclude(r => r.Event)
                .FirstOrDefaultAsync(t => t.Id == signed.t);

            if (ticket == null)
            {
                _logger.LogWarning("Ticket {id} not found", signed.t);
                errors.Add("Lístek nenalezen.");
                ViewBag.Errors = errors;
                return View("Error");
            }

            var evt = ticket.Registration.Event;

            if (evt.EndDate < DateTime.UtcNow)
            {
                _logger.LogWarning("Ticket {ticket} expired (event ended on {end})", ticket.Id, evt.EndDate);
                errors.Add("Platnost lístku vypršela – akce již proběhla.");
                ViewBag.Errors = errors;
                return View("Expired");
            }

            var userIdStr = User.FindFirst("Id")?.Value;
            if (!Guid.TryParse(userIdStr, out var currentUserId))
            {
                _logger.LogWarning("Missing or invalid 'Id' claim; re-challenging");
                return Challenge(
                    new AuthenticationProperties { RedirectUri = returnUrl },
                    CookieAuthenticationDefaults.AuthenticationScheme);
            }

            if (ticket.Registration.UserId == currentUserId)
            {
                _logger.LogWarning("Owner {owner} tried to redeem ticket {ticket} online", currentUserId, ticket.Id);
                errors.Add("Vlastníci lístků je nemohou uplatnit online. Zavolejte prosím na +420 123 456 789.");
                ViewBag.Errors = errors;
                return View("Error");
            }

            if (ticket.IsRedeemed)
            {
                return View("AlreadyRedeemed");
            }

            ticket.IsRedeemed = true;
            ticket.RedeemedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("Ticket {ticket} redeemed by user {user}", ticket.Id, currentUserId);
            return View("RedeemSuccess");
        }

        #endregion

    }
}
