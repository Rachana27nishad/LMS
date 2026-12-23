
using LMS.Models;

namespace LMS.Models
{
    public class StudentDashboardViewModel
    {
        public int TotalEnrolledCourses { get; set; }

        public int TotalAssignments { get; set; }

        public int SubmittedAssignments { get; set; }

        public int PendingAssignments { get; set; }

        public decimal TotalMarks { get; set; }

        // Lesson Progress
        public int TotalLessons { get; set; }

        public int CompletedLessons { get; set; }

        public int PendingLessons { get; set; }

        
       public decimal CourseCompletionPercentage { get; set; }
       
        public List<CourseProgressViewModel> CourseProgress { get; set; }
        = new List<CourseProgressViewModel>();
        
        public List<Submission> RecentSubmissions { get; set; }
        = new List<Submission>();
    }
}
