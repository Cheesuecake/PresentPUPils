using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PresentPUPils.Models;

namespace PresentPUPils.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        public DbSet<Student> Students { get; set; }
        public DbSet<ClassSection> ClassSections { get; set; }
        public DbSet<ClassEnrollment> ClassEnrollments { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<AttendanceSessions> AttendanceSessions { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); //required for IdentityDbContext

            builder.Entity<ClassSection>()
                .HasIndex(c => c.ClassCode)
                .IsUnique();

            builder.Entity<ClassEnrollment>()
                .HasIndex(e => new { e.ClassSectionId, e.UserId })
                .IsUnique();

            builder.Entity<AttendanceSessions>()
                .HasIndex(s => new { s.ClassSectionId, s.SessionDate })
                .IsUnique();

            builder.Entity<ClassEnrollment>()
                .HasOne(e => e.ClassSection)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.ClassSectionId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<ClassEnrollment>()
                .HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Prevents accidental deletion of Students or ClassSections on AttendanceRecords
            builder.Entity<AttendanceRecord>()
                .HasOne(a => a.Student)
                .WithMany(s => s.AttendanceRecords)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AttendanceRecord>()
                .HasOne(a => a.ClassSection)
                .WithMany(c => c.AttendanceRecords)
                .HasForeignKey(a => a.ClassSectionId)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}
