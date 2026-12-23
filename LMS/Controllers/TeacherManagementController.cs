
using LMS.Models;
using LMS.ViewModels;
using LMS.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TeacherManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public TeacherManagementController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Display all registered teachers
        public async Task<IActionResult> Index()
        {
            var teachers = await _userManager
                .GetUsersInRoleAsync("Teacher");

            var teacherList = teachers
                .OrderBy(t => t.FullName)
                .ToList();

            return View(teacherList);
        }

        // GET: Register Teacher
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // POST: Register Teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            TeacherRegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var teacher = new ApplicationUser
            {
                FullName = model.FullName,
                UserName = model.Email,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Role = "Teacher",
                EmailConfirmed = false,
                IsActive = true
            };

            var result = await _userManager.CreateAsync(
                teacher, model.Password);

            if (result.Succeeded)
            {
                var roleResult = await _userManager.AddToRoleAsync(
                    teacher, "Teacher");

                if (roleResult.Succeeded)
                {
                    TempData["SuccessMessage"] =
                        "Teacher registered successfully.";

                    return RedirectToAction(nameof(Index));
                }

                await _userManager.DeleteAsync(teacher);

                foreach (var error in roleResult.Errors)
                    ModelState.AddModelError("", error.Description);

                return View(model);
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // GET: Edit Teacher
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                return NotFound();
            }

            var model = new EditTeacherViewModel
            {
                Id = teacher.Id,
                FullName = teacher.FullName,
                Email = teacher.Email ?? "",
                PhoneNumber = teacher.PhoneNumber
            };

            return View(model);
        }

        // POST: Edit Teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            EditTeacherViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var teacher = await _userManager.FindByIdAsync(model.Id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                return NotFound();
            }

            var existingUser = await _userManager.FindByEmailAsync(
                model.Email);

            if (existingUser != null && existingUser.Id != teacher.Id)
            {
                ModelState.AddModelError(
                    "Email",
                    "This email address is already registered.");

                return View(model);
            }

            var oldEmail = teacher.Email;

            teacher.FullName = model.FullName;
            teacher.PhoneNumber = model.PhoneNumber;

            if (!string.Equals(
                oldEmail,
                model.Email,
                StringComparison.OrdinalIgnoreCase))
            {
                var emailResult = await _userManager.SetEmailAsync(
                    teacher, model.Email);

                if (!emailResult.Succeeded)
                {
                    foreach (var error in emailResult.Errors)
                        ModelState.AddModelError("", error.Description);

                    return View(model);
                }

                teacher.EmailConfirmed = false;

                if (string.Equals(
                    teacher.UserName,
                    oldEmail,
                    StringComparison.OrdinalIgnoreCase))
                {
                    var usernameResult = await _userManager.SetUserNameAsync(
                        teacher, model.Email);

                    if (!usernameResult.Succeeded)
                    {
                        foreach (var error in usernameResult.Errors)
                            ModelState.AddModelError("", error.Description);

                        return View(model);
                    }
                }
            }

            var result = await _userManager.UpdateAsync(teacher);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Teacher details updated successfully.";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // Deactivate Teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
                return NotFound();

            teacher.IsActive = false;
            teacher.LockoutEnabled = true;
            teacher.LockoutEnd = DateTimeOffset.MaxValue;

            var result = await _userManager.UpdateAsync(teacher);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "Teacher account deactivated successfully."
                    : "Unable to deactivate teacher account.";

            return RedirectToAction(nameof(Index));
        }

        // Activate Teacher
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
                return NotFound();

            teacher.IsActive = true;
            teacher.LockoutEnd = null;

            var result = await _userManager.UpdateAsync(teacher);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "Teacher account activated successfully."
                    : "Unable to activate teacher account.";

            return RedirectToAction(nameof(Index));
        }

        // Confirm / Unconfirm Teacher Email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEmailConfirmation(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
                return NotFound();

            teacher.EmailConfirmed = !teacher.EmailConfirmed;

            var result = await _userManager.UpdateAsync(teacher);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = teacher.EmailConfirmed
                    ? "Teacher email confirmed successfully."
                    : "Teacher email confirmation removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(", ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: Delete Teacher with Archive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var teacher = await _userManager.FindByIdAsync(id);

            if (teacher == null ||
                !await _userManager.IsInRoleAsync(teacher, "Teacher"))
            {
                return NotFound();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Save teacher details in archive
                var archive = new TeacherArchive
                {
                    OriginalTeacherId = teacher.Id,
                    FullName = teacher.FullName,
                    Email = teacher.Email,
                    PhoneNumber = teacher.PhoneNumber,
                    ArchivedAt = DateTime.Now
                };

                _context.TeacherArchives.Add(archive);

                // Preserve courses and remove only teacher assignment
                var assignedCourses = await _context.Courses
                    .Where(c => c.TeacherId == teacher.Id)
                    .ToListAsync();

                foreach (var course in assignedCourses)
                {
                    course.TeacherId = null;
                }

                await _context.SaveChangesAsync();

                // Delete teacher account
                var result = await _userManager.DeleteAsync(teacher);

                if (!result.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Teacher could not be deleted: " +
                        string.Join(", ", result.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(Index));
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Teacher deleted successfully. Teacher details have been archived and assigned courses have been preserved.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "An error occurred while deleting the teacher. No changes were saved.";

                return RedirectToAction(nameof(Index));
            }
        }
    }
}
