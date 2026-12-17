using Microsoft.EntityFrameworkCore;

namespace AviatZayav.Api.Infrastructure;

public class Database(DbContextOptions<Database> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Grade> Grades => Set<Grade>();
    public DbSet<Lesson> Lessons => Set<Lesson>();
    public DbSet<History> History => Set<History>();
    public DbSet<Attachment> Files => Set<Attachment>();
    public DbSet<Award> Awards => Set<Award>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<Audit> Audit => Set<Audit>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        m.Entity<User>().HasIndex(x => x.Login).IsUnique();
        m.Entity<User>().HasIndex(x => x.ApplicantId).IsUnique();
        m.Entity<Grade>().HasIndex(x => new { x.StudentId, x.LessonId }).IsUnique();
        m.Entity<Award>().HasIndex(x => x.RequestId).IsUnique();
        m.Entity<Payment>().HasIndex(x => new { x.AwardId, x.Period }).IsUnique();
        m.Entity<Award>().Property(x => x.Amount).HasPrecision(12, 2);
        m.Entity<Attachment>().HasIndex(x => new { x.RequestId, x.Version }).IsUnique();
    }
}
