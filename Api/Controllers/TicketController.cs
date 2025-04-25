using Microsoft.AspNetCore.Mvc;

namespace Application.Api.Controllers
{
    public class TicketController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
