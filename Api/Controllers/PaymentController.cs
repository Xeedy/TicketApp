using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;

namespace Application.Controllers
{
    public class CheckoutController : Controller
    {
        public CheckoutController()
        {
            StripeConfiguration.ApiKey = "sk_test_51RBgcbQSBzIJAAJ7JEO3oBnla02xrzNoVBhBnuP562iTFUK5lWLbayKlKK4gYYDufP4sKp8KgyBQt3h8iaFOKsMY00i269v86w";
        }

        [HttpPost]
        public IActionResult CreateCheckoutSession(decimal ticketPrice, int ticketCount, int eventId, string eventName)
        {
            if (ticketCount < 1)
            {
                return BadRequest("Počet lístků musí být alespoň 1.");
            }

            //var domain = "https://ap8vt-team-lorax.azurewebsites.net";
            //prepnuti na testovani na localhostu, jelikoz to nepresmeruje na azur stranku :D
            //cislo PORTU se muze LIŠIT !!!!!!!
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
            };

            var service = new SessionService();
            Session session = service.Create(options);

            return Redirect(session.Url);
        }


        public IActionResult Success(string session_id)
        {
            var service = new SessionService();
            var session = service.Get(session_id);

            ViewBag.Email = session.CustomerDetails?.Email ?? "Neznámý email";
            return View();
        }

        public IActionResult Cancel()
        {
            return View();
        }
    }
}
