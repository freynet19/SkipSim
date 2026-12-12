using Microsoft.EntityFrameworkCore;
using SkipSim.Persistence.Entities;

namespace SkipSim.Persistence;

public sealed class SkipSimDbContext(DbContextOptions<SkipSimDbContext> options) : DbContext(options)
{
    public DbSet<SemesterEntity> Semesters => Set<SemesterEntity>();

    /// <summary>The one place that decides how the app talks to PostgreSQL (used by the app, migrations and tests).</summary>
    public static void Configure(DbContextOptionsBuilder options, string connectionString) =>
        options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention();

    protected override void OnModelCreating(ModelBuilder model)
    {
        // Table names are explicit so they don't depend on which entities happen to have a DbSet.
        model.Entity<SemesterEntity>(semester =>
        {
            semester.ToTable("semesters");
            semester.HasMany(s => s.Rules).WithOne().HasForeignKey(rule => rule.SemesterId);
            semester.HasMany(s => s.Lessons).WithOne().HasForeignKey(lesson => lesson.SemesterId);
        });

        // Enums are stored as text so the tables stay readable in any SQL client.
        model.Entity<TeacherRuleEntity>(rule =>
        {
            rule.ToTable("teacher_rules");
            rule.HasKey(r => new { r.SemesterId, r.Subject });
            rule.Property(r => r.Subject).HasConversion<string>();
            rule.Property(r => r.Type).HasConversion<string>();
            rule.Property(r => r.ConditionA).HasConversion<string>();
            rule.Property(r => r.ConditionB).HasConversion<string>();
        });

        model.Entity<LessonEntity>(lesson =>
        {
            lesson.ToTable("lessons");
            lesson.HasKey(l => new { l.SemesterId, l.Day, l.Subject });
            lesson.Property(l => l.Subject).HasConversion<string>();
        });
    }
}
