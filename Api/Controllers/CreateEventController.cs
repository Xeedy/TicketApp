using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using Microsoft.Extensions.Logging;
using System;
using Application.Logging;

namespace Application.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CreateEventController(DatabaseContext context, ILogger<CreateEventController> logger) : ControllerBase
    {

        // GET: api/Events
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Event>>> GetAll()
        {
            return await context.Events.ToListAsync();
        }

        // GET: api/Events/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Event>> GetById(Guid id)
        {
            var existingEvent = await context.Events.FindAsync(id);
            if (existingEvent == null)
            {
                return NotFound();
            }
            return existingEvent;
        }

        // POST: api/Events
        [HttpPost]
        public async Task<ActionResult<Event>> CreateEvent([FromBody] Event newEvent)
        {
            // (Optional) Perform any validation or transformations here

            context.Events.Add(newEvent);
            await context.SaveChangesAsync();

            // Return 201 Created with a route to the new resource
            return CreatedAtAction(nameof(GetById), new { id = newEvent.Id }, newEvent);
        }

        // PUT: api/Events/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateEvent(Guid id, [FromBody] Event updatedEvent)
        {
            if (id != updatedEvent.Id)
            {
                return BadRequest("ID in URL does not match ID in request body.");
            }

            // Mark entity as modified
            context.Entry(updatedEvent).State = EntityState.Modified;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException) when (!EventExists(id))
            {
                return NotFound();
            }

            return NoContent(); // 204
        }

        // DELETE: api/Events/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteEvent(Guid id)
        {
            var existingEvent = await context.Events.FindAsync(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            context.Events.Remove(existingEvent);
            await context.SaveChangesAsync();

            return NoContent();
        }

        private bool EventExists(Guid id) =>
            context.Events.Any(e => e.Id == id);
    }
}
