
using System.ComponentModel.DataAnnotations;

namespace LMS.Models
{
    public class LessonProgress
    {
        public int LessonProgressId { get; set; }

        [Required]
        public string StudentId { get; set; } = string.Empty;

        public int LessonId { get; set; }

        public bool IsCompleted { get; set; } = false;

        public DateTime? CompletedAt { get; set; }

        public Lesson? Lesson { get; set; }
    }
}
