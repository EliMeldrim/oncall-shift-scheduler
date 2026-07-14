using Microsoft.EntityFrameworkCore;
using OnCallScheduler.Api.Models;

namespace OnCallScheduler.Api.Data;

public class SchedulerDbContext : DbContext
{
    public SchedulerDbContext(DbContextOptions<SchedulerDbContext> options) : base(options) { }

    public DbSet<StaffMember> StaffMembers => Set<StaffMember>();
    public DbSet<UnavailableRange> UnavailableRanges => Set<UnavailableRange>();
    public DbSet<ShiftAssignment> ShiftAssignments => Set<ShiftAssignment>();
    public DbSet<MonthSchedule> MonthSchedules => Set<MonthSchedule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StaffMember>(e =>
        {
            e.Property(s => s.Name).IsRequired().HasMaxLength(100);
            e.Property(s => s.Role).HasMaxLength(100);
            e.Property(s => s.Color).HasMaxLength(9);
            e.HasMany(s => s.UnavailableRanges)
                .WithOne(r => r.StaffMember)
                .HasForeignKey(r => r.StaffMemberId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShiftAssignment>(e =>
        {
            e.HasIndex(a => a.Date).IsUnique();
            e.HasIndex(a => a.Month);
            e.Property(a => a.Month).IsRequired().HasMaxLength(7);
            e.HasOne(a => a.StaffMember)
                .WithMany()
                .HasForeignKey(a => a.StaffMemberId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MonthSchedule>(e =>
        {
            e.HasKey(m => m.Month);
            e.Property(m => m.Month).HasMaxLength(7);
        });
    }
}
