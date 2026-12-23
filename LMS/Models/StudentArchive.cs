
using System.ComponentModel.DataAnnotations;

namespace LMS.Models
{
    public class StudentArchive
    {
        public int StudentArchiveId { get; set; }

        [Required]
        public string OriginalStudentId { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public DateTime ArchivedAt { get; set; } = DateTime.Now;
    }
}
