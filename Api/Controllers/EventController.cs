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

            if (model.RegistrationType == "Limited")
            {
                // Validate seats options based on selected SeatsType
                if (model.SeatsType == "Exact" && !model.ExactSeats.HasValue)
                {
                    ModelState.AddModelError("ExactSeats", "Zadejte prosím počet míst.");
                    return View("Create", model);
                }
                else if (model.SeatsType == "Range" && (!model.SeatsRangeMin.HasValue || !model.SeatsRangeMax.HasValue))
                {
                    ModelState.AddModelError("SeatsRangeMin", "Zadejte prosím minimální počet míst.");
                    ModelState.AddModelError("SeatsRangeMax", "Zadejte prosím maximální počet míst.");
                    return View("Create", model);
                }
                // For Infinity, you might assign a special value or simply skip storing a number.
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
                Tags = model.Tags,
                RegistrationType = model.RegistrationType,
                SeatsType = model.SeatsType,
                ExactSeats = model.ExactSeats,
                SeatsRangeMin = model.SeatsRangeMin,
                SeatsRangeMax = model.SeatsRangeMax,
                Longitude = model.Longitude,
                Latitude = model.Latitude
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
                Tags = existingEvent.Tags,
                RegistrationType = existingEvent.RegistrationType,
                SeatsType = existingEvent.SeatsType,
                ExactSeats = existingEvent.ExactSeats,
                SeatsRangeMin = existingEvent.SeatsRangeMin,
                SeatsRangeMax = existingEvent.SeatsRangeMax,
                Latitude = existingEvent.Latitude,
                Longitude = existingEvent.Longitude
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

            // Update basic event properties
            existingEvent.Name = model.Name;
            existingEvent.Description = model.Description;
            existingEvent.City = model.City;
            existingEvent.Address = model.Address;
            existingEvent.ZipCode = model.ZipCode;
            existingEvent.StartDate = startDateUtc;
            existingEvent.EndDate = endDateUtc;
            existingEvent.Tags = model.Tags;
            existingEvent.Latitude = model.Latitude;
            existingEvent.Longitude = model.Longitude;

            // Update registration and seats fields with nullification logic
            existingEvent.RegistrationType = model.RegistrationType;
            if (model.RegistrationType == "Limited")
            {
                existingEvent.SeatsType = model.SeatsType;
                if (model.SeatsType == "Exact")
                {
                    existingEvent.ExactSeats = model.ExactSeats;
                    existingEvent.SeatsRangeMin = null;
                    existingEvent.SeatsRangeMax = null;
                }
                else if (model.SeatsType == "Range")
                {
                    existingEvent.ExactSeats = null;
                    existingEvent.SeatsRangeMin = model.SeatsRangeMin;
                    existingEvent.SeatsRangeMax = model.SeatsRangeMax;
                }
                else if (model.SeatsType == "Infinity")
                {
                    existingEvent.ExactSeats = null;
                    existingEvent.SeatsRangeMin = null;
                    existingEvent.SeatsRangeMax = null;
                }
            }
            else
            {
                // For "Free" registration, clear all seats-related fields.
                existingEvent.SeatsType = null;
                existingEvent.ExactSeats = null;
                existingEvent.SeatsRangeMin = null;
                existingEvent.SeatsRangeMax = null;
            }

            // Handle image file update if a new image is provided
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
                return NotFound();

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
                NickName = existingEvent.User?.Nickname ?? "Neznámý uživatel",
                RegistrationType = existingEvent.RegistrationType,
                SeatsType = existingEvent.SeatsType,
                ExactSeats = existingEvent.ExactSeats,
                SeatsRangeMin = existingEvent.SeatsRangeMin,
                SeatsRangeMax = existingEvent.SeatsRangeMax,
                RegisteredCount = existingEvent.RegisteredCount
            };

            // Determine if current user is already registered.
            if (User?.Identity?.IsAuthenticated == true)
            {
                var userIdStr = User.FindFirstValue("Id");
                if (Guid.TryParse(userIdStr, out Guid userId))
                {
                    bool isRegistered = context.Registrations.Any(r => r.EventId == id && r.UserId == userId);
                    model.IsUserRegistered = isRegistered;
                }
            }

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

        #region Registration

        [HttpPost("register/{id}")]
        [Authorize]
        public async Task<IActionResult> Register(Guid id)
        {
            var userIdStr = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdStr, out Guid userId))
                return Unauthorized();

            var ev = await context.Events.FindAsync(id);
            if (ev == null)
                return NotFound();

            if (ev.RegistrationType != "Limited")
                return BadRequest("Registration is not available for this event.");

            if (context.Registrations.Any(r => r.EventId == id && r.UserId == userId))
                return BadRequest("You have already registered for this event.");

            int maxSeats = 0;
            if (ev.SeatsType == "Exact")
                maxSeats = ev.ExactSeats ?? 0;
            else if (ev.SeatsType == "Range")
                maxSeats = ev.SeatsRangeMax ?? 0;
            else if (ev.SeatsType == "Infinity")
                maxSeats = int.MaxValue;

            if (ev.RegisteredCount >= maxSeats)
                return BadRequest("No seats available.");

            var registration = new Registration
            {
                Id = Guid.NewGuid(),
                EventId = ev.Id,
                UserId = userId,
                RegistrationDate = DateTime.UtcNow
            };
            context.Registrations.Add(registration);
            ev.RegisteredCount++;

            await context.SaveChangesAsync();

            int availableSeats = maxSeats - ev.RegisteredCount;
            return Json(new
            {
                success = true,
                registeredCount = ev.RegisteredCount,
                availableSeats = availableSeats,
                seatsType = ev.SeatsType,
                maxSeats = maxSeats,
                minSeats = ev.SeatsRangeMin ?? 0
            });
        }

        #endregion

        #region CancelRegister

        [HttpPost("unregister/{id}")]
        [Authorize]
        public async Task<IActionResult> Unregister(Guid id)
        {
            var userIdStr = User.FindFirstValue("Id");
            if (!Guid.TryParse(userIdStr, out Guid userId))
                return Unauthorized();

            var ev = await context.Events.FindAsync(id);
            if (ev == null)
                return NotFound();

            var registration = context.Registrations.FirstOrDefault(r => r.EventId == id && r.UserId == userId);
            if (registration == null)
                return BadRequest("You are not registered for this event.");

            context.Registrations.Remove(registration);
            ev.RegisteredCount = Math.Max(0, ev.RegisteredCount - 1);
            await context.SaveChangesAsync();

            int maxSeats = 0;
            if (ev.SeatsType == "Exact")
                maxSeats = ev.ExactSeats ?? 0;
            else if (ev.SeatsType == "Range")
                maxSeats = ev.SeatsRangeMax ?? 0;
            else if (ev.SeatsType == "Infinity")
                maxSeats = int.MaxValue;

            int availableSeats = maxSeats - ev.RegisteredCount;
            return Json(new
            {
                success = true,
                registeredCount = ev.RegisteredCount,
                availableSeats = availableSeats,
                seatsType = ev.SeatsType,
                maxSeats = maxSeats,
                minSeats = ev.SeatsRangeMin ?? 0
            });
        }

        #endregion

        #region Poloha

        [HttpPost("nearby")]
        public IActionResult NearbyEvents([FromBody] NearbyEventsRequest request)
        {
            var events = context.Events
                .Include(e => e.User)
                .ToList()
                .Select(e => {
                    if (double.TryParse(e.Latitude, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double evLat) &&
                        double.TryParse(e.Longitude, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double evLon))
                    {
                        return new
                        {
                            Event = e,
                            Distance = GetDistance(request.UserLat, request.UserLon, evLat, evLon)
                        };
                    }
                    return null;
                })
                .Where(x => x != null)
                .OrderBy(x => x!.Distance)
                .ThenBy(x => x!.Event.StartDate)
                .Skip(request.Skip)
                .Take(request.Take)
                .ToList();

            var result = events.Select(x => new EventViewModel
            {
                Id = x!.Event.Id,
                UserId = x!.Event.UserId,
                Name = x!.Event.Name,
                Description = x!.Event.Description,
                City = x!.Event.City,
                Address = x!.Event.Address,
                ZipCode = x!.Event.ZipCode,
                StartDate = x!.Event.StartDate,
                EndDate = x!.Event.EndDate,
                Tags = x!.Event.Tags,
                NickName = x!.Event.User != null ? x!.Event.User.Nickname : "Neznámý uživatel",
                Distance = Math.Round(x!.Distance, 2)
            }).ToList();

            return Json(result);
        }


        private double GetDistance(double lat1, double lon1, double lat2, double lon2)
        {
            const double earthRadiusKm = 6371;
            double dLat = DegreesToRadians(lat2 - lat1);
            double dLon = DegreesToRadians(lon2 - lon1);

            double a = Math.Pow(Math.Sin(dLat / 2), 2) +
                       Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                       Math.Pow(Math.Sin(dLon / 2), 2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
            return earthRadiusKm * c;
        }

        private double DegreesToRadians(double degrees)
        {
            return degrees * Math.PI / 180;
        }

        public class NearbyEventsRequest
        {
            public double UserLat { get; set; }
            public double UserLon { get; set; }
            public int Skip { get; set; } = 0;
            public int Take { get; set; } = 10;
        }

        #endregion
    }
}
