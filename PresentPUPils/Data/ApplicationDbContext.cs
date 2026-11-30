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
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); //required for IdentityDbContext

            // Makes sure StudentNumber is unique
            builder.Entity<Student>()
                .HasIndex(s => s.StudentNumber)
                .IsUnique();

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
