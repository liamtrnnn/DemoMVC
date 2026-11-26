using DemoMVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DemoMVC.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Demo> Demos => Set<Demo>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Faculty> Faculties => Set<Faculty>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Faculty>()
            .HasIndex(faculty => faculty.FacultyName)
            .IsUnique();
        builder.Entity<Student>()
            .HasOne(student => student.Faculty)
            .WithMany(faculty => faculty.Students)
            .HasForeignKey(student => student.FacultyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
