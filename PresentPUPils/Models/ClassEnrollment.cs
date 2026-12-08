namespace PresentPUPils.Models
{
    public class ClassEnrollment
    {
        public int Id { get; set; }

        public int ClassSectionId { get; set; }
        public ClassSection? ClassSection { get; set; }

        public string StudentId { get; set; } = string.Empty;
        public ApplicationUser? Student { get; set; }

        public bool IsSecretary { get; set; } = false;
        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}
