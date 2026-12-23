
namespace LMS.Models
{
    public class Enrollment
    {
        public int EnrollmentId { get; set; }

        public string StudentId { get; set; } = string.Empty;

        public int CourseId { get; set; }

        public DateTime EnrollmentDate { get; set; } = DateTime.Now;

        public bool IsActive { get; set; } = true;

        public DateTime? UnenrolledDate { get; set; }

        public Course? Course { get; set; }
    }
}
