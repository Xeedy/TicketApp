using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using Application.Logging;
using Application.Api.Models;

namespace Application.Api.Controllers
{
    [Route("event")]
    public class EventController(DatabaseContext context, ILogger<EventController> logger) : Controller
    {
        [HttpGet("")]
        [HttpGet("index")]
        public IActionResult Index()
        {
            var allEvents = context.Events.ToList();

            var eventViewModels = allEvents.Select(e => new EventViewModel
            {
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

        [HttpGet("create")]
        [Authorize]
        public IActionResult Create()
        {
            return View("Create");
        }

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CreateSubmit(Event model)
        {
            if (!ModelState.IsValid)
            {
                return View("Create", model);
            }

            model.Id = Guid.NewGuid();
            await context.Events.AddAsync(model);
            await context.SaveChangesAsync();

            Log.CreatedEvent(logger, model.Id);

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("edit/{id}")]
        [Authorize]
        public IActionResult Edit(Guid id)
        {
            var existingEvent = context.Events.Find(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            return View("Edit", existingEvent);
        }

        [HttpPost("edit/{id}")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> EditSubmit(Guid id, Event model)
        {
            if (id != model.Id)
            {
                return BadRequest("ID mismatch");
            }

            if (!ModelState.IsValid)
            {
                return View("Edit", model);
            }

            context.Entry(model).State = EntityState.Modified;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!context.Events.Any(e => e.Id == id))
                {
                    return NotFound();
                }
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("delete/{id}")]
        [Authorize]
        public IActionResult Delete(Guid id)
        {
            var existingEvent = context.Events.Find(id);
            if (existingEvent == null)
            {
                return NotFound();
            }
            return View("Delete", existingEvent);
        }

        [HttpPost("delete/{id}")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> DeleteConfirm(Guid id)
        {
            var existingEvent = await context.Events.FindAsync(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            context.Events.Remove(existingEvent);
            await context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
