
using LMS.Data;
using LMS.Models;
using LMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Admin")]
    public class StudentManagementController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public StudentManagementController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        // Display all registered students
        public async Task<IActionResult> Index()
        {
            var students = await _userManager
                .GetUsersInRoleAsync("Student");

            var studentList = students
                .OrderBy(s => s.FullName)
                .ToList();

            return View(studentList);
        }

        // Display Edit Student Form
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            var model = new EditStudentViewModel
            {
                Id = student.Id,
                FullName = student.FullName,
                Email = student.Email ?? "",
                PhoneNumber = student.PhoneNumber
            };

            return View(model);
        }

        // Save Edited Student Details
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(EditStudentViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var student = await _userManager.FindByIdAsync(model.Id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            var newEmail = model.Email.Trim();

            var existingUser =
                await _userManager.FindByEmailAsync(newEmail);

            if (existingUser != null && existingUser.Id != student.Id)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");

                return View(model);
            }

            student.FullName = model.FullName.Trim();
            student.PhoneNumber = model.PhoneNumber?.Trim();

            if (!string.Equals(
                student.Email,
                newEmail,
                StringComparison.OrdinalIgnoreCase))
            {
                var oldEmail = student.Email;

                var emailResult =
                    await _userManager.SetEmailAsync(student, newEmail);

                if (!emailResult.Succeeded)
                {
                    foreach (var error in emailResult.Errors)
                    {
                        ModelState.AddModelError(
                            nameof(model.Email), error.Description);
                    }

                    return View(model);
                }

                // Changing email requires fresh confirmation
                student.EmailConfirmed = false;

                if (string.Equals(
                    student.UserName,
                    oldEmail,
                    StringComparison.OrdinalIgnoreCase))
                {
                    var usernameResult =
                        await _userManager.SetUserNameAsync(student, newEmail);

                    if (!usernameResult.Succeeded)
                    {
                        foreach (var error in usernameResult.Errors)
                        {
                            ModelState.AddModelError(
                                nameof(model.Email), error.Description);
                        }

                        return View(model);
                    }
                }
            }

            var updateResult =
                await _userManager.UpdateAsync(student);

            if (updateResult.Succeeded)
            {
                TempData["SuccessMessage"] =
                    "Student details updated successfully!";

                return RedirectToAction(nameof(Index));
            }

            foreach (var error in updateResult.Errors)
                ModelState.AddModelError("", error.Description);

            return View(model);
        }

        // Deactivate Student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(string id)
        {
            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            student.IsActive = false;
            student.LockoutEnabled = true;
            student.LockoutEnd = DateTimeOffset.MaxValue;

            var result = await _userManager.UpdateAsync(student);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "Student account deactivated successfully."
                    : "Unable to deactivate student account.";

            return RedirectToAction(nameof(Index));
        }

        // Activate Student
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Activate(string id)
        {
            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            student.IsActive = true;
            student.LockoutEnd = null;

            var result = await _userManager.UpdateAsync(student);

            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded
                    ? "Student account activated successfully."
                    : "Unable to activate student account.";

            return RedirectToAction(nameof(Index));
        }

        // Confirm / Unconfirm Student Email
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleEmailConfirmation(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            student.EmailConfirmed = !student.EmailConfirmed;

            var result = await _userManager.UpdateAsync(student);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = student.EmailConfirmed
                    ? "Student email confirmed successfully."
                    : "Student email confirmation removed successfully.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    string.Join(", ", result.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Index));
        }

        // Permanently Delete Student with Archive
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            if (string.IsNullOrEmpty(id))
                return NotFound();

            var student = await _userManager.FindByIdAsync(id);

            if (student == null ||
                !await _userManager.IsInRoleAsync(student, "Student"))
                return NotFound();

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Archive student details before deletion
                var archive = new StudentArchive
                {
                    OriginalStudentId = student.Id,
                    FullName = student.FullName,
                    Email = student.Email,
                    PhoneNumber = student.PhoneNumber,
                    ArchivedAt = DateTime.Now
                };

                _context.StudentArchives.Add(archive);

                await _context.SaveChangesAsync();

                // Delete Identity account
                var deleteResult =
                    await _userManager.DeleteAsync(student);

                if (!deleteResult.Succeeded)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        string.Join(", ",
                            deleteResult.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(Index));
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    "Student permanently deleted. Student details have been archived.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "An error occurred. Student account was not deleted.";

                return RedirectToAction(nameof(Index));
            }
        }
    }
}