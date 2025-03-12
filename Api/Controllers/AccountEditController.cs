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

namespace Application.Api.Controllers
{
    [Route("account/edit")]
    [Authorize]
    public class AccountEditController(DatabaseContext databaseContext, ILogger<AccountEditController> logger) : Controller
    {

        #region Editace Nickname

        [HttpGet("nickname")]
        public IActionResult EditNickname()
        {
            var userId = User.GetId();
            var user = databaseContext.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                logger.LogWarning("User not found with id: {Id}", userId);
                return RedirectToAction("Index", "Account");
            }

            var model = new ChangeNicknameViewModel { Nickname = user.Nickname };
            return View("EditNickname", model);
        }

        [HttpPost("nickname")]
        public async Task<IActionResult> EditNickname(ChangeNicknameViewModel model)
        {
            if (!ModelState.IsValid)
                return View("EditNickname", model);

            var userId = User.GetId();
            var user = databaseContext.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                logger.LogWarning("User not found with id: {Id}", userId);
                return RedirectToAction("Index", "Account");
            }

            user.Nickname = model.Nickname;
            databaseContext.Users.Update(user);
            await databaseContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Nickname was successfully changed.";
            return RedirectToAction("Index", "Account");
        }

        #endregion

        #region Editace Profilového Obrázku

        [HttpGet("profile-image")]
        public IActionResult EditProfileImage()
        {
            return View("EditProfileImage", new ChangeProfileImageViewModel());
        }

        [HttpPost("profile-image")]
        public async Task<IActionResult> EditProfileImage(ChangeProfileImageViewModel model)
        {
            if (model.ProfileImage == null || model.ProfileImage.Length == 0)
            {
                ModelState.AddModelError("ProfileImage", "Please select an image.");
                return View("EditProfileImage", model);
            }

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

            var imageUrl = "/images/" + uniqueFileName;

            var userId = User.GetId();
            var user = databaseContext.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                logger.LogWarning("User not found with id: {Id}", userId);
                return RedirectToAction("Index", "Account");
            }

            user.ProfileImageUrl = imageUrl;
            databaseContext.Users.Update(user);
            await databaseContext.SaveChangesAsync();

            var claims = new List<Claim>
            {
                new("Id", user.Id.ToString()),
                new(ClaimTypes.Name, user.Nickname),
                new(ClaimTypes.Email, user.Email),
                new(ClaimTypes.Role, user.Role),
                new Claim("ProfileImageUrl", Url.Action("GetProfileImage", "Account", new { id = user.Id }) ?? "~/images/DefaultProfilePicture.jpg")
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
                authProperties
            );

            TempData["SuccessMessage"] = "Profile picture was successfully changed.";
            return RedirectToAction("Index", "Account");
        }

        #endregion

        #region Změna Hesla

        [HttpGet("password")]
        public IActionResult ChangePassword()
        {
            return View("ChangePassword", new ChangePasswordViewModel());
        }

        [HttpPost("password")]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View("ChangePassword", model);

            var userId = User.GetId();
            var user = databaseContext.Users.FirstOrDefault(u => u.Id == userId);
            if (user == null)
            {
                logger.LogWarning("User not found with id: {Id}", userId);
                return RedirectToAction("Index", "Account");
            }

            if (!Password.Verify(model.OldPassword, user.PasswordHash, user.PasswordSalt))
            {
                ModelState.AddModelError("OldPassword", "Old password is incorrect.");
                return View("ChangePassword", model);
            }

            if (model.NewPassword != model.ConfirmNewPassword)
            {
                ModelState.AddModelError("ConfirmNewPassword", "New passwords do not match.");
                return View("ChangePassword", model);
            }

            var (newSalt, newHash) = Password.Create(model.NewPassword);
            user.PasswordSalt = newSalt;
            user.PasswordHash = newHash;
            databaseContext.Users.Update(user);
            await databaseContext.SaveChangesAsync();

            TempData["SuccessMessage"] = "Password was successfully changed.";
            return RedirectToAction("Index", "Account");
        }

        #endregion
    }
}
