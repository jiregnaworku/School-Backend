using Microsoft.EntityFrameworkCore;
using SchoolBackend.Models;

namespace SchoolBackend.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Guardian> Guardians => Set<Guardian>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<StudentIdCardMetadata> StudentIdCardMetadata => Set<StudentIdCardMetadata>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<TeacherDocument> TeacherDocuments => Set<TeacherDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(u => u.Id);
            entity.HasIndex(u => u.StaffId).IsUnique();
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Student>(entity =>
        {
            entity.ToTable("Students");
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.StudentId).IsUnique();

            entity.HasMany(s => s.Guardians)
                .WithOne(g => g.Student)
                .HasForeignKey(g => g.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(s => s.Documents)
                .WithOne(d => d.Student)
                .HasForeignKey(d => d.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Guardian>(entity =>
        {
            entity.ToTable("StudentGuardians");
            entity.HasKey(g => g.DbId);
        });

        modelBuilder.Entity<StudentDocument>(entity =>
        {
            entity.ToTable("StudentDocuments");
            entity.HasKey(d => d.DbId);
        });

        modelBuilder.Entity<StudentIdCardMetadata>(entity =>
        {
            entity.ToTable("StudentIdCardMetadata");
            entity.HasKey(metadata => metadata.StudentDbId);
            entity.HasIndex(metadata => metadata.VerificationToken).IsUnique();
            entity.Property(metadata => metadata.VerificationToken).HasMaxLength(64).IsRequired();
            entity.HasOne(metadata => metadata.Student)
                .WithOne()
                .HasForeignKey<StudentIdCardMetadata>(metadata => metadata.StudentDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Teacher>(entity =>
        {
            entity.ToTable("Teachers");
            entity.HasKey(t => t.Id);
            entity.HasIndex(t => t.StaffId).IsUnique();

            entity.HasMany(t => t.Documents)
                .WithOne(d => d.Teacher)
                .HasForeignKey(d => d.TeacherDbId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TeacherDocument>(entity =>
        {
            entity.ToTable("TeacherDocuments");
            entity.HasKey(d => d.DbId);
        });
    }
}
