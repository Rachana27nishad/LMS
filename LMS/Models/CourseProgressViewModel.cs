
namespace LMS.Models
{
    public class CourseProgressViewModel
    {
        public int CourseId { get; set; }

        public string CourseName { get; set; } = string.Empty;

        public int TotalLessons { get; set; }

        public int CompletedLessons { get; set; }

        public int PendingLessons { get; set; }

        public decimal CompletionPercentage { get; set; }
    }
}
