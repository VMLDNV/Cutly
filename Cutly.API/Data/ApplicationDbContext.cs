using Cutly.API.Models.Users;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Cutly.API.Models.Business;
using Cutly.API.Models.Salon;
using Cutly.API.Models.Appointments;
using Cutly.API.Models.Reviews;
using Cutly.API.Models.Favorites;
using NetTopologySuite.Geometries;

namespace Cutly.API.Data;

public class ApplicationDbContext
    : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
    public DbSet<Business> Businesses => Set<Business>();
    public DbSet<Salon> Salons => Set<Salon>();
    public DbSet<SalonEmployee> SalonEmployees => Set<SalonEmployee>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceCategory> ServiceCategories => Set<ServiceCategory>();
    public DbSet<ServiceSubcategory> ServiceSubcategories => Set<ServiceSubcategory>();
    public DbSet<EmployeeService> EmployeeServices => Set<EmployeeService>();
    public DbSet<EmployeeWorkingHour> EmployeeWorkingHours => Set<EmployeeWorkingHour>();
    public DbSet<EmployeeTimeOff> EmployeeTimeOffs => Set<EmployeeTimeOff>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<FavoriteSalon> FavoriteSalons => Set<FavoriteSalon>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Salon>()
            .Property(s => s.Location)
            .HasColumnType("geography (point, 4326)");

        builder.Entity<Business>()
            .HasOne(b => b.Category)
            .WithMany(c => c.Businesses)
            .HasForeignKey(b => b.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Business>()
            .HasOne(b => b.Subcategory)
            .WithMany(sc => sc.Businesses)
            .HasForeignKey(b => b.SubcategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Service Category
        builder.Entity<ServiceCategory>()
            .Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Entity<ServiceCategory>()
            .HasIndex(c => c.Name)
            .IsUnique();

        // Service Subcategory
        builder.Entity<ServiceSubcategory>()
            .Property(sc => sc.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Entity<ServiceSubcategory>()
            .HasOne(sc => sc.Category)
            .WithMany(c => c.Subcategories)
            .HasForeignKey(sc => sc.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ServiceSubcategory>()
            .HasIndex(sc => new { sc.CategoryId, sc.Name })
            .IsUnique();

        builder.Entity<Service>()
            .Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(150);

        builder.Entity<Service>()
            .HasOne(s => s.Category)
            .WithMany(c => c.Services)
            .HasForeignKey(s => s.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Service>()
            .HasOne(s => s.Subcategory)
            .WithMany(sc => sc.Services)
            .HasForeignKey(s => s.SubcategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SalonEmployee>()
            .HasOne(se => se.Salon)
            .WithMany()
            .HasForeignKey(se => se.SalonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SalonEmployee>()
            .HasOne(se => se.Employee)
            .WithMany()
            .HasForeignKey(se => se.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<SalonEmployee>()
            .HasIndex(se => new { se.SalonId, se.EmployeeId })
            .IsUnique();

        builder.Entity<EmployeeService>()
            .HasOne(es => es.SalonEmployee)
            .WithMany()
            .HasForeignKey(es => es.SalonEmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EmployeeService>()
            .HasOne(es => es.Service)
            .WithMany()
            .HasForeignKey(es => es.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<EmployeeService>()
            .HasIndex(es => new { es.SalonEmployeeId, es.ServiceId })
            .IsUnique();

        builder.Entity<EmployeeService>()
            .Property(es => es.Price)
            .HasPrecision(10, 2);

        builder.Entity<EmployeeService>()
            .ToTable("EmployeeServices", table =>
            {
                table.HasCheckConstraint(
                    "CK_EmployeeServices_Price",
                    "\"Price\" >= 0");

                table.HasCheckConstraint(
                    "CK_EmployeeServices_DurationMinutes",
                    "\"DurationMinutes\" > 0");
            });
        builder.Entity<EmployeeWorkingHour>()
            .HasOne(wh => wh.SalonEmployee)
            .WithMany()
            .HasForeignKey(wh => wh.SalonEmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EmployeeWorkingHour>()
            .HasIndex(wh => new
            {
                wh.SalonEmployeeId,
                wh.DayOfWeek
            })
            .IsUnique();

        builder.Entity<EmployeeWorkingHour>()
            .ToTable("EmployeeWorkingHours", table =>
            {
                table.HasCheckConstraint(
                    "CK_EmployeeWorkingHours_DayOfWeek",
                    "\"DayOfWeek\" BETWEEN 1 AND 7");

                table.HasCheckConstraint(
                    "CK_EmployeeWorkingHours_TimeRange",
                    "\"IsDayOff\" = TRUE OR \"EndTime\" > \"StartTime\"");
            });

        builder.Entity<EmployeeTimeOff>()
            .HasOne(to => to.SalonEmployee)
            .WithMany()
            .HasForeignKey(to => to.SalonEmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<EmployeeTimeOff>()
            .ToTable("EmployeeTimeOffs", table =>
            {
                table.HasCheckConstraint(
                    "CK_EmployeeTimeOffs_DateRange",
                    "\"EndDateTime\" > \"StartDateTime\"");
            });

        builder.Entity<Appointment>()
            .HasOne(a => a.Customer)
            .WithMany()
            .HasForeignKey(a => a.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.SalonEmployee)
            .WithMany()
            .HasForeignKey(a => a.SalonEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.EmployeeService)
            .WithMany()
            .HasForeignKey(a => a.EmployeeServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .Property(a => a.Price)
            .HasPrecision(10, 2);

        builder.Entity<Appointment>()
            .ToTable("Appointments", table =>
            {
                table.HasCheckConstraint(
                    "CK_Appointments_DateRange",
                    "\"EndDateTime\" > \"StartDateTime\"");

                table.HasCheckConstraint(
                    "CK_Appointments_Price",
                    "\"Price\" >= 0");
            });

        builder.Entity<Appointment>()
            .HasIndex(a => new
            {
                a.SalonEmployeeId,
                a.StartDateTime
            });

        builder.Entity<Review>()
            .HasOne(r => r.Appointment)
            .WithOne()
            .HasForeignKey<Review>(r => r.AppointmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Review>()
            .HasOne(r => r.Customer)
            .WithMany()
            .HasForeignKey(r => r.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Review>()
            .HasIndex(r => r.AppointmentId)
            .IsUnique();

        builder.Entity<Review>()
            .ToTable("Reviews", table =>
            {
                table.HasCheckConstraint(
                    "CK_Reviews_Rating",
                    "\"Rating\" BETWEEN 1 AND 5");
            });

        builder.Entity<FavoriteSalon>()
            .HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(f => f.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FavoriteSalon>()
            .HasOne(f => f.Salon)
            .WithMany()
            .HasForeignKey(f => f.SalonId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FavoriteSalon>()
            .HasIndex(f => new { f.UserId, f.SalonId })
            .IsUnique();


    }
}
