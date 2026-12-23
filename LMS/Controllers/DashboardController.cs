
using LMS.Data;
using LMS.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LMS.Controllers
{
    [Authorize(Roles = "Student")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var studentId = _userManager.GetUserId(User);

            if (studentId == null)
                return Challenge();

            var enrolledCourseIds = await _context.Enrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToListAsync();

            var submissions = await _context.Submissions
                .Where(s => s.StudentId == studentId)
                .Include(s => s.Assignment)
                .ThenInclude(a => a!.Course)
                .OrderByDescending(s => s.SubmittedAt)
                .ToListAsync();

            var totalAssignments = await _context.Assignments
                .CountAsync(a => enrolledCourseIds.Contains(a.CourseId));

            var submittedAssignments = submissions
                .Select(s => s.AssignmentId)
                .Distinct()
                .Count();

            // Overall Lesson Progress
            var totalLessons = await _context.Lessons
                .CountAsync(l => enrolledCourseIds.Contains(l.CourseId));

            var completedLessons = await _context.LessonProgresses
                .CountAsync(p =>
                    p.StudentId == studentId &&
                    p.IsCompleted &&
                    enrolledCourseIds.Contains(p.Lesson!.CourseId));

            var pendingLessons = Math.Max(
                0, totalLessons - completedLessons);

            decimal completionPercentage = totalLessons > 0
                ? Math.Round((decimal)completedLessons / totalLessons * 100, 2)
                : 0;

            // Course-wise Progress
            var enrolledCourses = await _context.Courses
                .Where(c => enrolledCourseIds.Contains(c.CourseId))
                .ToListAsync();

            var courseProgressList = new List<CourseProgressViewModel>();

            foreach (var course in enrolledCourses)
            {
                var courseTotalLessons = await _context.Lessons
                    .CountAsync(l => l.CourseId == course.CourseId);

                var courseCompletedLessons = await _context.LessonProgresses
                    .CountAsync(p =>
                        p.StudentId == studentId &&
                        p.IsCompleted &&
                        p.Lesson!.CourseId == course.CourseId);

                var coursePendingLessons = Math.Max(
                    0, courseTotalLessons - courseCompletedLessons);

                decimal coursePercentage = courseTotalLessons > 0
                    ? Math.Round(
                        (decimal)courseCompletedLessons /
                        courseTotalLessons * 100, 2)
                    : 0;

                courseProgressList.Add(new CourseProgressViewModel
                {
                    CourseId = course.CourseId,
                    CourseName = course.CourseName,
                    TotalLessons = courseTotalLessons,
                    CompletedLessons = courseCompletedLessons,
                    PendingLessons = coursePendingLessons,
                    CompletionPercentage = coursePercentage
                });
            }

            var dashboard = new StudentDashboardViewModel
            {
                TotalEnrolledCourses = enrolledCourseIds.Count,

                TotalAssignments = totalAssignments,

                SubmittedAssignments = submittedAssignments,

                PendingAssignments = Math.Max(
                    0, totalAssignments - submittedAssignments),

                TotalMarks = submissions
                    .Where(s => s.Marks != null)
                    .Sum(s => s.Marks ?? 0),

                TotalLessons = totalLessons,

                CompletedLessons = completedLessons,

                PendingLessons = pendingLessons,

                CourseCompletionPercentage = completionPercentage,

                CourseProgress = courseProgressList,

                RecentSubmissions = submissions
                    .Take(5)
                    .ToList()
            };

            return View(dashboard);
        }
    }
}
