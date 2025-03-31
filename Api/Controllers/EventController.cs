using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using Application.Logging;
using Application.Api.Models;
using System.Security.Claims;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace Application.Api.Controllers
{
    [Route("event")]
    public class EventController(DatabaseContext context, ILogger<EventController> logger, IWebHostEnvironment env) : Controller
    {
        #region Index

        [HttpGet("")]
        [HttpGet("index")]
        public IActionResult Index(string? searchQuery)
        {
            var loggedInUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("Id");

            var eventsQuery = context.Events
                .OrderBy(e => e.StartDate)
                .Include(e => e.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                searchQuery = searchQuery.ToLower();
                var eventsList = eventsQuery.ToList();
                eventsList = eventsList.Where(e =>
                        e.Name.ToLower().Contains(searchQuery) ||
                        e.Description.ToLower().Contains(searchQuery) ||
                        (e.Tags != null && e.Tags.ToLower().Split(new char[] { ',' })
                            .Any(tag => tag.Trim().Contains(searchQuery)))
                    ).ToList();
                eventsQuery = eventsList.AsQueryable();
            }
            else if (!string.IsNullOrWhiteSpace(loggedInUserId) && Guid.TryParse(loggedInUserId, out Guid userIdGuid))
            {
                eventsQuery = eventsQuery.Where(e => e.UserId == userIdGuid);
            }

            var userEvents = eventsQuery.ToList();

            Log.CreatedEvent(logger, searchQuery);

            var eventViewModels = userEvents.Select(e => new EventViewModel
            {
                Id = e.Id,
                UserId = e.UserId,
                Name = e.Name,
                Description = e.Description,
                City = e.City,
                Address = e.Address,
                ZipCode = e.ZipCode,
                StartDate = e.StartDate,
                EndDate = e.EndDate,
                Tags = e.Tags,
                NickName = e.User != null ? e.User.Nickname : User.Identity?.Name ?? "Neznámý uživatel"
            }).ToList();

            return View("Index", eventViewModels);
        }

        #endregion

        #region Create

        [HttpGet("create")]
        [Authorize]
        public IActionResult Create()
        {
            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId))
            {
                return Unauthorized();
            }

            var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            var nowPrague = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, pragueTimeZone);

            var model = new EventViewModel
            {
                UserId = userId,
                StartDate = nowPrague,
                EndDate = nowPrague.AddHours(1)
            };
            return View("Create", model);
        }

        [HttpPost("create")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> CreateSubmit(EventViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("Create", model);
            }

            var userIdString = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdString, out Guid userId))
            {
                return Unauthorized();
            }

            var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            DateTime startDateUtc = TimeZoneInfo.ConvertTimeToUtc(model.StartDate, pragueTimeZone);
            DateTime endDateUtc = TimeZoneInfo.ConvertTimeToUtc(model.EndDate, pragueTimeZone);

            if (startDateUtc < DateTime.UtcNow)
            {
                ModelState.AddModelError("StartDate", "Datum zahájení nesmí být v minulosti.");
                return View("Create", model);
            }

            if (endDateUtc < startDateUtc)
            {
                ModelState.AddModelError("EndDate", "Datum ukončení nesmí být před datem zahájení.");
                return View("Create", model);
            }

            var user = await context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound("Uživatel nenalezen");
            }

            var entity = new Event
            {
                Id = Guid.NewGuid(),
                Name = model.Name,
                Description = model.Description,
                StartDate = startDateUtc,
                EndDate = endDateUtc,
                City = model.City,
                ZipCode = model.ZipCode,
                Address = model.Address,
                UserId = user.Id,
                User = user,
                Tags = model.Tags
            };

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                if (model.ImageFile.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError("ImageFile", "Obrázek nesmí být větší než 2MB.");
                    return View("Create", model);
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("ImageFile", "Nepodporovaný formát souboru. Podporovány jsou jpg, jpeg, png, webp.");
                    return View("Create", model);
                }

                using (var image = await Image.LoadAsync(model.ImageFile.OpenReadStream()))
                {
                    image.Mutate(x => x.AutoOrient()
                                        .Resize(new ResizeOptions
                                        {
                                            Size = new Size(1036, 584),
                                            Mode = ResizeMode.Crop
                                        }));

                    using (var ms = new MemoryStream())
                    {
                        await image.SaveAsWebpAsync(ms, new SixLabors.ImageSharp.Formats.Webp.WebpEncoder { Quality = 80 });
                        entity.ImageData = ms.ToArray();
                        entity.ImageMimeType = "image/webp";
                    }
                }
            }

            await context.Events.AddAsync(entity);
            await context.SaveChangesAsync();

            Log.CreatedEvent(logger, entity.Id);

            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Edit

        [HttpGet("edit/{id}")]
        [Authorize]
        public IActionResult Edit(Guid id)
        {
            var existingEvent = context.Events.Find(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            var model = new EventViewModel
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
                Tags = existingEvent.Tags
            };


            return View("Edit", model);
        }

        [HttpPost("edit/{id}")]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> EditSubmit(Guid id, EventViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest("ID mismatch");
            }

            if (!ModelState.IsValid)
            {
                return View("Edit", model);
            }

            var existingEvent = await context.Events.FindAsync(id);
            if (existingEvent == null)
            {
                return NotFound();
            }

            var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
            DateTime startDateUtc = TimeZoneInfo.ConvertTimeToUtc(model.StartDate, pragueTimeZone);
            DateTime endDateUtc = TimeZoneInfo.ConvertTimeToUtc(model.EndDate, pragueTimeZone);

            if (startDateUtc < DateTime.UtcNow)
            {
                ModelState.AddModelError("StartDate", "Datum zahájení nesmí být v minulosti.");
                return View("Edit", model);
            }

            if (endDateUtc < startDateUtc)
            {
                ModelState.AddModelError("EndDate", "Datum ukončení nesmí být před datem zahájení.");
                return View("Edit", model);
            }

            existingEvent.Name = model.Name;
            existingEvent.Description = model.Description;
            existingEvent.City = model.City;
            existingEvent.Address = model.Address;
            existingEvent.ZipCode = model.ZipCode;
            existingEvent.StartDate = startDateUtc;
            existingEvent.EndDate = endDateUtc;
            existingEvent.Tags = model.Tags;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                if (model.ImageFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError("ImageFile", "Obrázek nesmí být větší než 5MB.");
                    return View("Edit", model);
                }

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                var ext = Path.GetExtension(model.ImageFile.FileName).ToLowerInvariant();
                if (!allowedExtensions.Contains(ext))
                {
                    ModelState.AddModelError("ImageFile", "Nepodporovaný formát souboru. Podporovány jsou jpg, jpeg, png, webp.");
                    return View("Edit", model);
                }

                using (var image = await Image.LoadAsync(model.ImageFile.OpenReadStream()))
                {
                    image.Mutate(x => x.AutoOrient()
                                        .Resize(new ResizeOptions
                                        {
                                            Size = new Size(1036, 584),
                                            Mode = ResizeMode.Crop
                                        }));

                    using (var ms = new MemoryStream())
                    {
                        await image.SaveAsWebpAsync(ms, new SixLabors.ImageSharp.Formats.Webp.WebpEncoder { Quality = 80 });
                        existingEvent.ImageData = ms.ToArray();
                        existingEvent.ImageMimeType = "image/webp";
                    }
                }
            }

            context.Entry(existingEvent).State = EntityState.Modified;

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

        #endregion

        #region Delete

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

            var comments = context.Comments.Where(c => c.EventId == id);

            context.Comments.RemoveRange(comments);

            context.Events.Remove(existingEvent);

            await context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        #endregion

        #region Details

        [HttpGet("details/{id}")]
        public IActionResult Details(Guid id)
        {
            var existingEvent = context.Events
                .Include(e => e.User)
                .FirstOrDefault(e => e.Id == id);

            if (existingEvent == null)
            {
                return NotFound();
            }

            var pragueTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");

            var model = new EventViewModel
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

            model.Comments = context.Comments
                .Where(c => c.EventId == id)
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

            return View("Details", model);
        }

        #endregion

        #region Image

        [HttpGet("image/{id}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult GetImage(Guid id)
        {
            var ev = context.Events.Find(id);
            if (ev == null || ev.ImageData == null)
            {
                var filePath = Path.Combine(env.WebRootPath, "images", "placeholder-picture.webp");
                return PhysicalFile(filePath, "image/webp");
            }
            return File(ev.ImageData, ev.ImageMimeType ?? "image/webp");
        }

        #endregion
    }
}
