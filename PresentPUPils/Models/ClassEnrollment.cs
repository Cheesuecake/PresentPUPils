namespace PresentPUPils.Models
{
    public class ClassEnrollment
    {
        public int Id { get; set; }

        public int ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        public string UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}
