using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using Application.Logging;
using Application.Api.Models;
using System.Security.Claims;

namespace Application.Api.Controllers
{
    [Route("comment")]
    public class CommentController(DatabaseContext context, ILogger<CommentController> logger) : Controller
    {
        #region Create

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CreateSubmit(CommentViewModel model)
        {
            if (!ModelState.IsValid)
            {
                if (string.IsNullOrWhiteSpace(model.Content))
                {
                    if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                    {
                        return Json(new { success = false, errors = new[] { "Komentář nemůže být prázdný nebo obsahovat pouze mezery." } });
                    }
                    ModelState.AddModelError("Content", "Komentář nemůže být prázdný nebo obsahovat pouze mezery.");
                    return View("~/Views/Event/Details.cshtml", new EventViewModel { NewComment = model });
                }

                if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                {
                    return Json(new { success = false, errors = ModelState.Values.SelectMany(v => v.Errors) });
                }

                var existingEvent = context.Events
                    .Include(e => e.User)
                    .FirstOrDefault(e => e.Id == model.EventId);
                if (existingEvent == null)
                {
                    return NotFound();
                }
                var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
                var eventModel = new EventViewModel
                {
                    Id = existingEvent.Id,
                    UserId = existingEvent.UserId,
                    Name = existingEvent.Name,
                    Description = existingEvent.Description,
                    City = existingEvent.City,
                    Address = existingEvent.Address,
                    ZipCode = existingEvent.ZipCode,
                    StartDate = TimeZoneInfo.ConvertTimeFromUtc(existingEvent.StartDate, pragueTimeZone),
                    EndDate = TimeZoneInfo.ConvertTimeFromUtc(existingEvent.EndDate, pragueTimeZone),
                    NickName = existingEvent.User?.Nickname ?? "Neznámý uživatel"
                };
                eventModel.Comments = context.Comments
                    .Where(c => c.EventId == model.EventId)
                    .Include(c => c.User)
                    .OrderBy(c => c.CreatedAt)
                    .Select(c => new CommentViewModel
                    {
                        Id = c.Id,
                        Content = c.Content,
                        CreatedAt = c.CreatedAt,
                        EventId = c.EventId,
                        UserId = c.UserId,
                        NickName = c.User == null ? "Neznámý uživatel" : c.User.Nickname
                    })
                    .ToList();
                eventModel.NewComment = model;
                return View("~/Views/Event/Details.cshtml", eventModel);
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId) || userId != model.UserId)
            {
                return Unauthorized();
            }
            var evnt = await context.Events.FindAsync(model.EventId);
            if (evnt == null)
            {
                return NotFound("Event not found.");
            }
            var user = await context.Users.FindAsync(model.UserId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            var comment = new Comment
            {
                Id = Guid.NewGuid(),
                Content = model.Content,
                CreatedAt = DateTime.UtcNow,
                EventId = model.EventId,
                UserId = model.UserId,
                User = user,
                Event = evnt
            };

            await context.Comments.AddAsync(comment);
            await context.SaveChangesAsync();

            Log.CreatedComment(logger, comment.Id);

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
            {
                var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
                var localCreatedAt = TimeZoneInfo.ConvertTimeFromUtc(comment.CreatedAt, pragueTimeZone);
                return Json(new
                {
                    success = true,
                    comment = new
                    {
                        id = comment.Id,
                        content = comment.Content,
                        createdAt = localCreatedAt.ToString("dd.MM.yyyy HH:mm"),
                        nickName = user.Nickname ?? "Neznámý uživatel"
                    }
                });
            }

            return RedirectToAction("Details", "Event", new { id = model.EventId });
        }

        #endregion

        #region Edit

        [HttpGet("edit/{id}")]
        [Authorize]
        public async Task<IActionResult> Edit(Guid id)
        {
            var comment = await context.Comments.FindAsync(id);
            if (comment == null)
            {
                return NotFound();
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId) || comment.UserId != userId)
            {
                return Unauthorized();
            }

            var model = new CommentViewModel
            {
                Id = comment.Id,
                Content = comment.Content,
                EventId = comment.EventId,
                UserId = comment.UserId,
                CreatedAt = comment.CreatedAt
            };

            return View("Edit", model);
        }

        [HttpPost("edit/{id}")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> EditSubmit(Guid id, CommentViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest("ID mismatch.");
            }

            if (!ModelState.IsValid)
            {
                return View("Edit", model);
            }

            var comment = await context.Comments.FindAsync(id);
            if (comment == null)
            {
                return NotFound();
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId) || comment.UserId != userId)
            {
                return Unauthorized();
            }

            comment.Content = model.Content;
            context.Entry(comment).State = EntityState.Modified;

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!context.Comments.Any(c => c.Id == id))
                {
                    return NotFound();
                }
                throw;
            }

            return RedirectToAction("Details", "Event", new { id = comment.EventId });
        }

        #endregion

        #region Delete

        [HttpGet("delete/{id}")]
        [Authorize]
        public async Task<IActionResult> Delete(Guid id)
        {
            var comment = await context.Comments.FindAsync(id);
            if (comment == null)
            {
                return NotFound();
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId) || comment.UserId != userId)
            {
                return Unauthorized();
            }
            return View("Delete", comment);
        }

        [HttpPost("delete/{id}")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> DeleteConfirm(Guid id)
        {
            var comment = await context.Comments.FindAsync(id);
            if (comment == null)
            {
                return NotFound();
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId) || comment.UserId != userId)
            {
                return Unauthorized();
            }

            context.Comments.Remove(comment);
            await context.SaveChangesAsync();

            return RedirectToAction("Details", "Event", new { id = comment.EventId });
        }

        #endregion
    }
}
