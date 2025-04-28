using System.Security.Claims;
using Application.Api.Extensions;
using Application.Api.Models;
using Application.Core;
using Application.Infastructure.Database;
using System.Drawing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Logging;
using System.Drawing.Imaging;
using Microsoft.EntityFrameworkCore;

namespace Application.Api.Controllers;

[Route("account")]
public class AccountController(DatabaseContext databaseContext, ILogger<AccountController> logger) : Controller
{
    #region Index

    [HttpGet]
    [Authorize]
    public IActionResult Index()
    {
        var id = User.GetId();
        Log.AccountAccess(logger, id);

        var user = databaseContext.Users.FirstOrDefault(u => u.Id == id);
        if (user == null)
        {
            Log.NoUserFound(logger, id);
            return NotFound("Uživatel nenalezen.");
        }

        var profileImageUrl = user.ProfileImageData != null
            ? Url.Action("GetProfileImage", "Account", new { id = user.Id })
            : null;

        return View("Account", new AccountViewModel
        {
            Nickname = user.Nickname,
            Email = user.Email,
            Name = user.Name,
            Surname = user.Surname,
            ProfileImageUrl = profileImageUrl ?? "~/images/DefaultProfilePicture.jpg"
        });
    }

    #endregion

    #region Login
    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        Log.LoginURLRequest(logger, returnUrl);

        if (User.Identity?.IsAuthenticated == true)
        {
            Log.UserAuthenticated(logger);
            return RedirectToAction("Index", "Home");
        }

        return View("Login", new LoginViewModel
        {
            ReturnUrl = returnUrl
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> LoginSubmit(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            Log.InvalidLoginModelState(logger, model.Email);
            return View("Login", model);
        }

        Log.LoginAttemptInitiated(logger, model.Email);

        var user = databaseContext.Users.FirstOrDefault(u => u.Email == model.Email);
        if (user == null)
        {
            Log.LoginAttemptFailedNoUser(logger, model.Email);
            return View("Login", model with { Message = "Neplatné přihlašovací údaje." });
        }

        if (!Password.Verify(model.Password, user.PasswordHash, user.PasswordSalt))
        {
            Log.LoginAttemptFailedInvalidPassword(logger, model.Email);
            return View("Login", model with { Message = "Neplatné přihlašovací údaje." });
        }

        Log.SendingLoginRequest(logger, HttpContext.Request.Path);

        var claims = new List<Claim>
        {
            new("Id", user.Id.ToString()),
            new(ClaimTypes.Name, user.Nickname),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Role, user.Role),
            new("ProfileImageUrl", Url.Action("GetProfileImage", "Account", new { id = user.Id })
                                  ?? "~/images/DefaultProfilePicture.jpg"),
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties
        {
            AllowRefresh = true,
            IsPersistent = true
        };

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        Log.UserLoggedInSuccessfully(logger, model.Email);

        return string.IsNullOrWhiteSpace(model.ReturnUrl)
            ? RedirectToAction("Index", "Home")
            : Redirect(model.ReturnUrl);
    }

    #endregion

    #region Register

    [HttpGet("register")]
    public IActionResult Register()
    {
        Log.RegisterPageRequested(logger);
        return View("Register", new RegisterViewModel());
    }

    [HttpPost("register")]
    public async Task<IActionResult> RegisterSubmit(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            Log.InvalidRegistrationModelState(logger, model.Email);
            return View("Register", model);
        }

        Log.RegistrationAttempt(logger, model.Email);

        var existingUser = databaseContext.Users.FirstOrDefault(u => u.Email == model.Email);
        if (existingUser != null)
        {
            Log.RegistrationFailedUserExists(logger, model.Email);
            ModelState.AddModelError("Email", "Uživatel s tímto emailem již existuje");
            return View("Register", model);
        }

        if (model.Password != model.PasswordRepeat)
        {
            ModelState.AddModelError("PasswordRepeat", "Hesla se neshodují.");
            return View("Register", model);
        }

        if (!IsValidPassword(model.Password))
        {
            ModelState.AddModelError("Password", "Heslo musí mít alespoň 6 znaků, obsahovat velké písmeno a číslo.");
            return View("Register", model);
        }

        var (passwordSalt, passwordHash) = Password.Create(model.Password);

        var newUser = new UserDo
        {
            Id = Guid.NewGuid(),
            Nickname = model.Nickname,
            Email = model.Email,
            Name = model.Name,
            Surname = model.Surname,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            Role = string.Empty,
        };

        if (model.ProfileImage is { Length: > 0 })
        {
            using var memoryStream = new MemoryStream();
            await model.ProfileImage.CopyToAsync(memoryStream);
            var imageData = memoryStream.ToArray();

            byte[] transcodedData;
            using (var ms = new MemoryStream(imageData))
            using (var image = Image.FromStream(ms))
            using (var newStream = new MemoryStream())
            {
                var jpegEncoder = ImageCodecInfo.GetImageDecoders()
                    .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
                var encoderParams = new EncoderParameters(1);
                encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);

                if (jpegEncoder != null)
                {
                    image.Save(newStream, jpegEncoder, encoderParams);
                }
                else
                {
                    image.Save(newStream, ImageFormat.Jpeg);
                }
                transcodedData = newStream.ToArray();
            }

            newUser.ProfileImageData = transcodedData;

            newUser.ProfileImageUrl = Url.Action("GetProfileImage", "Account", new { id = newUser.Id });
        }

        await databaseContext.Users.AddAsync(newUser);
        await databaseContext.SaveChangesAsync();

        Log.UserRegisteredSuccessfully(logger, model.Email);
        TempData["SuccessMessage"] = "Registrace proběhla úspěšně. Nyní se můžete přihlásit.";
        return RedirectToAction("Login");
    }

    #endregion

    #region PasswordValidation
    private bool IsValidPassword(string password)
    {
        var passwordRegex = new System.Text.RegularExpressions.Regex(@"^(?=.*[A-Z])(?=.*\d).{6,}$");
        return passwordRegex.IsMatch(password);
    }

    #endregion

    #region ProfileImage

    [HttpGet("profileimage/{id}")]
    public IActionResult GetProfileImage(Guid id)
    {
        var user = databaseContext.Users.FirstOrDefault(u => u.Id == id);
        if (user == null || user.ProfileImageData == null)
        {
            var defaultImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/DefaultProfilePicture.jpg");
            var defaultImageBytes = System.IO.File.ReadAllBytes(defaultImagePath);
            return File(defaultImageBytes, "image/jpeg");
        }
        // ODDĚLAT
        return File(user.ProfileImageData, "image/jpeg");
    }

    [HttpPost("upload")]
    [Authorize]
    public async Task<IActionResult> UploadImage(IFormFile profileImage)
    {
        if (profileImage == null || profileImage.Length == 0)
        {
            return BadRequest("Nebyl nahrán žádný soubor.");
        }

        var userId = User.GetId();
        var user = databaseContext.Users.FirstOrDefault(u => u.Id == userId);
        if (user == null)
        {
            return NotFound("Uživatel nebyl nalezen.");
        }

        byte[] imageData;
        using (var memoryStream = new MemoryStream())
        {
            await profileImage.CopyToAsync(memoryStream);
            imageData = memoryStream.ToArray();
        }

        byte[] transcodedData;
        using (var ms = new MemoryStream(imageData))
        using (var image = Image.FromStream(ms))
        using (var newStream = new MemoryStream())
        {
            var jpegEncoder = ImageCodecInfo.GetImageDecoders()
                .FirstOrDefault(c => c.FormatID == ImageFormat.Jpeg.Guid);
            var encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 90L);

            if (jpegEncoder != null)
            {
                image.Save(newStream, jpegEncoder, encoderParams);
            }
            else
            {
                image.Save(newStream, ImageFormat.Jpeg);
            }
            transcodedData = newStream.ToArray();
        }

        user.ProfileImageData = transcodedData;
        user.ProfileImageUrl = Url.Action("GetProfileImage", "Account", new { id = user.Id });

        databaseContext.Users.Update(user);
        await databaseContext.SaveChangesAsync();

        var imageUrl = Url.Action("GetProfileImage", "Account", new { id = user.Id });
        return Ok(new { ImageUrl = imageUrl });
    }

    #endregion

    #region Logout

    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.GetId();
        Log.UserLoggingOut(logger, userId);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        Log.UserLoggedOutSuccessfully(logger, userId);
        return RedirectToAction("Index", "Home");
    }

    #endregion

    #region MyTickets

    [Authorize]
    public async Task<IActionResult> MyTickets()
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var userId))
            return Challenge();

        var tickets = await databaseContext.Tickets
            .Include(t => t.Registration)
              .ThenInclude(r => r.Event)
            .Where(t => t.Registration.UserId == userId)
            .Select(t => new TicketViewModel
            {
                Id = t.Id,
                EventName = t.Registration.Event.Name,
                EventDate = t.Registration.Event.StartDate,
                IsRedeemed = t.IsRedeemed,
                RedeemUrl = Url.Action(
                    "Redeem",
                    "Ticket",
                    new { token = t.Token },
                    Request.Scheme,
                    Request.Host.ToString()
                )!
            })
            .ToListAsync();

        return View(tickets);
    }


    #endregion
}
