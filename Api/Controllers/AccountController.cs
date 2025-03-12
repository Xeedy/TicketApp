using System.Security.Claims;
using Application.Api.Extensions;
using Application.Api.Models;
using Application.Core;
using Application.Infastructure.Database;
using Application.Infastructure.Database.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Logging;

namespace Application.Api.Controllers;

[Route("account")]
public class AccountController(DatabaseContext databaseContext, ILogger<AccountController> logger) : Controller
{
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
        }

        return View("Account", new AccountViewModel
        {
            Nickname = user?.Nickname ?? string.Empty,
            Email = user?.Email ?? string.Empty,
            Name = user?.Name ?? string.Empty,
            Surname = user?.Surname ?? string.Empty,
            ProfileImageUrl = user?.ProfileImageUrl
        });
    }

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
            return View("Login", model with { Message = "Invalid credentials" });
        }

        if (!Password.Verify(model.Password, user.PasswordHash, user.PasswordSalt))
        {
            Log.LoginAttemptFailedInvalidPassword(logger, model.Email);
            return View("Login", model with { Message = "Invalid credentials" });
        }

        Log.SendingLoginRequest(logger, HttpContext.Request.Path);

        var claims = new List<Claim>
{
    new("Id", user.Id.ToString()),
    new(ClaimTypes.Name, user.Nickname),
    new(ClaimTypes.Email, user.Email),
    new(ClaimTypes.Role, user.Role),
    new Claim("ProfileImageUrl", user.ProfileImageUrl ?? "~/images/DefaultProfilePicture.jpg"),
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

        return string.IsNullOrEmpty(model.ReturnUrl)
            ? RedirectToAction("Index", "Home")
            : Redirect(model.ReturnUrl);
    }

    [HttpGet("register")]
    public IActionResult Register()
    {
        Log.RegisterPageRequested(logger);
        return View("Register", new RegisterViewModel());
    }

    [HttpPost("upload")]
    public async Task<IActionResult> UploadImage(IFormFile profileImage)
    {
        if (profileImage == null || profileImage.Length == 0)
        {
            return BadRequest("No file uploaded.");
        }

        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
        var uniqueFileName = Guid.NewGuid().ToString() + "_" + profileImage.FileName;
        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            await profileImage.CopyToAsync(stream);
        }

        var imageUrl = "/images/" + uniqueFileName;
        return Ok(new { ImageUrl = imageUrl });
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

        var user = databaseContext.Users.FirstOrDefault(u => u.Email == model.Email);
        if (user != null)
        {
            Log.RegistrationFailedUserExists(logger, model.Email);
            return View("RegisterSuccess");
        }

        string? imageUrl = null;
        if (model.ProfileImage is { Length: > 0 })
        {
            var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images");
            if (!Directory.Exists(uploadsFolder))
            {
                Directory.CreateDirectory(uploadsFolder);
            }
            var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ProfileImage.FileName;
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await model.ProfileImage.CopyToAsync(stream);
            }
            imageUrl = "/images/" + uniqueFileName;
        }

        var (passwordSalt, passwordHash) = Password.Create(model.Password);
        var newUser = new UserDo
        {
            Id = default,
            Nickname = model.Nickname,
            Email = model.Email,
            Name = model.Name,
            Surname = model.Surname,
            PasswordHash = passwordHash,
            PasswordSalt = passwordSalt,
            Role = string.Empty,
            ProfileImageUrl = imageUrl
        };

        await databaseContext.Users.AddAsync(newUser);
        await databaseContext.SaveChangesAsync();

        Log.UserRegisteredSuccessfully(logger, model.Email);
        return View("RegisterSuccess");
    }


    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.GetId();
        Log.UserLoggingOut(logger, userId);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        Log.UserLoggedOutSuccessfully(logger, userId);
        return RedirectToAction("Index", "Home");
    }
}
