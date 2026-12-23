
using System.ComponentModel.DataAnnotations;

namespace LMS.Models
{
    public class Assignment
    {
        public int AssignmentId { get; set; }

        [Required]
        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public int CourseId { get; set; }

        public DateTime DueDate { get; set; }

        public Course? Course { get; set; }
    }
}
