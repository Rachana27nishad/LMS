
using LMS.Models;
using LMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System.IO;
using System.Linq;

namespace LMS.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            IWebHostEnvironment webHostEnvironment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // ================= STUDENT REGISTRATION =================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                Role = "Student"
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user, "Student");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }

                await _signInManager.SignInAsync(
                    user, isPersistent: false);

                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // ================= ADMIN REGISTRATION =================

        [Authorize(Roles = "SuperAdmin")]
        [HttpGet]
        public IActionResult AdminRegister()
        {
            return View();
        }

        [Authorize(Roles = "SuperAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdminRegister(
            AdminRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true,
                Role = "Admin"
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user, "Admin");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }

                TempData["Message"] =
                    "Admin account created successfully!";

                return RedirectToAction("Index", "SuperAdmin");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // ================= TEACHER REGISTRATION =================

        [Authorize(Roles = "SuperAdmin")]
        [HttpGet]
        public IActionResult TeacherRegister()
        {
            return View();
        }

        [Authorize(Roles = "SuperAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TeacherRegister(
            TeacherRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                EmailConfirmed = true,
                Role = "Teacher"
            };

            var result = await _userManager.CreateAsync(
                user, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    user, "Teacher");

                if (!roleResult.Succeeded)
                {
                    await _userManager.DeleteAsync(user);

                    foreach (var error in roleResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }

                TempData["Message"] =
                    "Teacher account created successfully!";

                return RedirectToAction("Index", "SuperAdmin");
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // ================= SEPARATE LOGIN PAGES =================

        [HttpGet]
        public IActionResult Login()
        {
            return RedirectToAction(nameof(StudentLogin));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Login(LoginViewModel model)
        {
            return LoginByRole(
                model, "Student", nameof(StudentLogin), "Dashboard");
        }

        // ================= SUPERADMIN LOGIN =================

        [HttpGet]
        public IActionResult SuperAdminLogin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> SuperAdminLogin(LoginViewModel model)
        {
            return LoginByRole(
                model, "SuperAdmin", nameof(SuperAdminLogin), "SuperAdmin");
        }

        // ================= ADMIN LOGIN =================

        [HttpGet]
        public IActionResult AdminLogin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> AdminLogin(LoginViewModel model)
        {
            return LoginByRole(
                model, "Admin", nameof(AdminLogin), "AdminDashboard");
        }

        // ================= TEACHER LOGIN =================

        [HttpGet]
        public IActionResult TeacherLogin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> TeacherLogin(LoginViewModel model)
        {
            return LoginByRole(
                model, "Teacher", nameof(TeacherLogin), "TeacherDashboard");
        }

        // ================= STUDENT LOGIN =================

        [HttpGet]
        public IActionResult StudentLogin()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> StudentLogin(LoginViewModel model)
        {
            return LoginByRole(
                model, "Student", nameof(StudentLogin), "Dashboard");
        }

        // ================= COMMON ROLE-BASED LOGIN =================

        private async Task<IActionResult> LoginByRole(
            LoginViewModel model,
            string requiredRole,
            string viewName,
            string dashboardController)
        {
            if (!ModelState.IsValid)
                return View(viewName, model);

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError("", "Invalid email or password.");
                return View(viewName, model);
            }

            // Check user role
            var hasRequiredRole =
                await _userManager.IsInRoleAsync(user, requiredRole);

            if (!hasRequiredRole)
            {
                ModelState.AddModelError(
                    "",
                    $"This account is not registered as {requiredRole}.");

                return View(viewName, model);
            }

            // Check account activation for Teacher and Student only
            if ((requiredRole == "Teacher" || requiredRole == "Student")
                && !user.IsActive)
            {
                ModelState.AddModelError(
                    "",
                    "Your account has been deactivated. Please contact the administrator.");

                return View(viewName, model);
            }

            // Check password and lockout status
            var passwordResult =
                await _signInManager.CheckPasswordSignInAsync(
                    user, model.Password, lockoutOnFailure: false);

            if (passwordResult.IsLockedOut)
            {
                ModelState.AddModelError(
                    "",
                    "Your account is locked. Contact administrator.");

                return View(viewName, model);
            }

            if (!passwordResult.Succeeded)
            {
                ModelState.AddModelError(
                    "",
                    "Invalid email or password.");

                return View(viewName, model);
            }

            await _signInManager.SignInAsync(user, model.RememberMe);

            return RedirectToAction("Index", dashboardController);
        }

        // ================= ACCESS DENIED =================

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ================= PROFILE GET =================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email!,
                PhoneNumber = user.PhoneNumber,
                ExistingProfilePicture = user.ProfilePicture
            };

            return View(model);
        }

        // ================= PROFILE UPDATE =================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                model.ExistingProfilePicture = user.ProfilePicture;
                return View(model);
            }

            user.FullName = model.FullName;
            user.PhoneNumber = model.PhoneNumber;

            string? newPicturePath = null;

            if (model.ProfilePicture != null &&
                model.ProfilePicture.Length > 0)
            {
                if (model.ProfilePicture.Length > 2 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        "ProfilePicture",
                        "Image size must not exceed 2 MB.");

                    model.ExistingProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                var extension = Path.GetExtension(
                    model.ProfilePicture.FileName).ToLowerInvariant();

                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        "ProfilePicture",
                        "Only JPG, JPEG and PNG images are allowed.");

                    model.ExistingProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                if (!await IsValidImage(model.ProfilePicture, extension))
                {
                    ModelState.AddModelError(
                        "ProfilePicture",
                        "Invalid image file.");

                    model.ExistingProfilePicture = user.ProfilePicture;
                    return View(model);
                }

                var uploadFolder = Path.Combine(
                    _webHostEnvironment.WebRootPath,
                    "profile-pictures");

                Directory.CreateDirectory(uploadFolder);

                var fileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadFolder, fileName);

                using (var stream = new FileStream(
                    filePath, FileMode.CreateNew))
                {
                    await model.ProfilePicture.CopyToAsync(stream);
                }

                newPicturePath = "/profile-pictures/" + fileName;
                user.ProfilePicture = newPicturePath;
            }

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                if (newPicturePath != null &&
                    !string.IsNullOrEmpty(model.ExistingProfilePicture))
                {
                    DeleteProfilePicture(model.ExistingProfilePicture);
                }

                TempData["Message"] = "Profile updated successfully!";
                return RedirectToAction(nameof(Profile));
            }

            if (newPicturePath != null)
                DeleteProfilePicture(newPicturePath);

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            user.ProfilePicture = model.ExistingProfilePicture;
            model.ExistingProfilePicture = user.ProfilePicture;

            return View(model);
        }

        // ================= IMAGE VALIDATION =================

        private async Task<bool> IsValidImage(
            IFormFile file, string extension)
        {
            byte[] header = new byte[8];

            using var stream = file.OpenReadStream();

            int bytesRead = await stream.ReadAsync(
                header, 0, header.Length);

            if (extension == ".png")
            {
                byte[] pngSignature =
                {
                    137, 80, 78, 71, 13, 10, 26, 10
                };

                return bytesRead == 8 &&
                    header.SequenceEqual(pngSignature);
            }

            if (extension == ".jpg" || extension == ".jpeg")
            {
                return bytesRead >= 3 &&
                    header[0] == 255 &&
                    header[1] == 216 &&
                    header[2] == 255;
            }

            return false;
        }

        // ================= DELETE OLD PROFILE IMAGE =================

        private void DeleteProfilePicture(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return;

            var fileName = Path.GetFileName(imagePath);

            var filePath = Path.Combine(
                _webHostEnvironment.WebRootPath,
                "profile-pictures",
                fileName);

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }

        // ================= REMOVE PROFILE PICTURE =================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveProfilePicture()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var oldPicture = user.ProfilePicture;
            user.ProfilePicture = null;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                DeleteProfilePicture(oldPicture);
                TempData["Message"] = "Profile picture removed successfully!";
            }
            else
            {
                TempData["Message"] =
                    "Unable to remove profile picture.";
            }

            return RedirectToAction(nameof(Profile));
        }

        // ================= CHANGE PASSWORD GET =================

        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        // ================= CHANGE PASSWORD POST =================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return NotFound();

            var result = await _userManager.ChangePasswordAsync(
                user, model.CurrentPassword, model.NewPassword);

            if (result.Succeeded)
            {
                await _signInManager.RefreshSignInAsync(user);

                TempData["Message"] = "Password changed successfully!";
                return RedirectToAction(nameof(Profile));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // ================= LOGOUT =================

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }
    }
}
