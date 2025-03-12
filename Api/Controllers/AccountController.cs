using System.Security.Claims;
using Application.Api.Extensions;
using Application.Api.Models;
using Application.Core;
using Application.Infastructure.Database;
using System.Drawing;
using Application.Infastructure.Database.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Logging;
using System.Drawing.Imaging;

namespace Application.Api.Controllers;

[Route("account")]
public class AccountController : Controller
{
    private readonly DatabaseContext _databaseContext;
    private readonly ILogger<AccountController> _logger;

    public AccountController(DatabaseContext databaseContext, ILogger<AccountController> logger)
    {
        _databaseContext = databaseContext;
        _logger = logger;
    }

    [HttpGet]
    [Authorize]
    public IActionResult Index()
    {
        var id = User.GetId();
        Log.AccountAccess(_logger, id);

        var user = _databaseContext.Users.FirstOrDefault(u => u.Id == id);
        if (user == null)
        {
            Log.NoUserFound(_logger, id);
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

    [HttpGet("login")]
    public IActionResult Login(string? returnUrl)
    {
        Log.LoginURLRequest(_logger, returnUrl);

        if (User.Identity?.IsAuthenticated == true)
        {
            Log.UserAuthenticated(_logger);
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
            Log.InvalidLoginModelState(_logger, model.Email);
            return View("Login", model);
        }

        Log.LoginAttemptInitiated(_logger, model.Email);

        var user = _databaseContext.Users.FirstOrDefault(u => u.Email == model.Email);
        if (user == null)
        {
            Log.LoginAttemptFailedNoUser(_logger, model.Email);
            return View("Login", model with { Message = "Invalid credentials" });
        }

        if (!Password.Verify(model.Password, user.PasswordHash, user.PasswordSalt))
        {
            Log.LoginAttemptFailedInvalidPassword(_logger, model.Email);
            return View("Login", model with { Message = "Invalid credentials" });
        }

        Log.SendingLoginRequest(_logger, HttpContext.Request.Path);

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

        Log.UserLoggedInSuccessfully(_logger, model.Email);

        return string.IsNullOrEmpty(model.ReturnUrl)
            ? RedirectToAction("Index", "Home")
            : Redirect(model.ReturnUrl);
    }

    [HttpGet("register")]
    public IActionResult Register()
    {
        Log.RegisterPageRequested(_logger);
        return View("Register", new RegisterViewModel());
    }

    [HttpPost("register")]
    public async Task<IActionResult> RegisterSubmit(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            Log.InvalidRegistrationModelState(_logger, model.Email);
            return View("Register", model);
        }

        Log.RegistrationAttempt(_logger, model.Email);

        var existingUser = _databaseContext.Users.FirstOrDefault(u => u.Email == model.Email);
        if (existingUser != null)
        {
            Log.RegistrationFailedUserExists(_logger, model.Email);
            return View("Register", model with { Message = "Uživatel s tímto emailem již existuje" });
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

        await _databaseContext.Users.AddAsync(newUser);
        await _databaseContext.SaveChangesAsync();

        Log.UserRegisteredSuccessfully(_logger, model.Email);
        return View("RegisterSuccess");
    }

    [HttpGet("profileimage/{id}")]
    public IActionResult GetProfileImage(Guid id)
    {
        var user = _databaseContext.Users.FirstOrDefault(u => u.Id == id);
        if (user == null || user.ProfileImageData == null)
        {
            var defaultImagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/DefaultProfilePicture.jpg");
            var defaultImageBytes = System.IO.File.ReadAllBytes(defaultImagePath);
            return File(defaultImageBytes, "image/jpeg");
        }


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
        var user = _databaseContext.Users.FirstOrDefault(u => u.Id == userId);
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

        _databaseContext.Users.Update(user);
        await _databaseContext.SaveChangesAsync();

        var imageUrl = Url.Action("GetProfileImage", "Account", new { id = user.Id });
        return Ok(new { ImageUrl = imageUrl });
    }

    [HttpGet("logout")]
    public async Task<IActionResult> Logout()
    {
        var userId = User.GetId();
        Log.UserLoggingOut(_logger, userId);

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        Log.UserLoggedOutSuccessfully(_logger, userId);
        return RedirectToAction("Index", "Home");
    }
}
