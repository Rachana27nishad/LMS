
using System.ComponentModel.DataAnnotations;

namespace LMS.Models
{
    public class TeacherArchive
    {
        public int TeacherArchiveId { get; set; }

        [Required]
        public string OriginalTeacherId { get; set; } = string.Empty;

        [Required]
        public string FullName { get; set; } = string.Empty;

        public string? Email { get; set; }

        public string? PhoneNumber { get; set; }

        public DateTime ArchivedAt { get; set; } = DateTime.Now;
    }
}
