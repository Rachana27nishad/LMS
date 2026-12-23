
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LMS.Models
{
    public class Submission
    {
        public int SubmissionId { get; set; }

        [Required]
        public int AssignmentId { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        public string AnswerText { get; set; } = string.Empty;

        public string? FilePath { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        [Column(TypeName = "decimal(18,2)")]
        public decimal? Marks { get; set; }

        public string? Feedback { get; set; }

        public Assignment? Assignment { get; set; }
    }
}
