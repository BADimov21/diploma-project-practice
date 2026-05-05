using System;
using System.Collections.Generic;
using HireMe.Persistence.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using DotNetEnv;

namespace HireMe.Persistence.Data.Context;

/// <summary>
/// Database context for the HireMe application using Entity Framework Core.
/// Inherits from IdentityDbContext for ASP.NET Core Identity integration.
/// Manages all entity sets and database configuration.
/// </summary>
public partial class HireMeDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, int>
{
    public HireMeDbContext()
    {
        Env.Load();
    }

    public HireMeDbContext(DbContextOptions<HireMeDbContext> options)
        : base(options)
    {
        Env.Load();
    }

    public virtual DbSet<Application> Applications { get; set; }

    public virtual DbSet<ApplicationReview> ApplicationReviews { get; set; }

    public virtual DbSet<Candidate> Candidates { get; set; }

    public virtual DbSet<CandidateEducation> CandidateEducations { get; set; }

    public virtual DbSet<CandidateSkill> CandidateSkills { get; set; }

    public virtual DbSet<Interview> Interviews { get; set; }

    public virtual DbSet<JobPosition> JobPositions { get; set; }

    public virtual DbSet<JobPositionSkill> JobPositionSkills { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            // Connection string is read from environment variable or falls back to default
            var connectionString = Environment.GetEnvironmentVariable("ConnectionString") 
                                   ?? @"Server=.\SQLEXPRESS;Database=HireMe;Trusted_Connection=True;TrustServerCertificate=True;";
            optionsBuilder.UseSqlServer(connectionString);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Application>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Applicat__3214EC07C3942459");

            entity.Property(e => e.AppliedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Status).HasDefaultValue("Applied");

            entity.HasOne(d => d.Candidate).WithMany(p => p.Applications)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_Candidates");

            entity.HasOne(d => d.JobPosition).WithMany(p => p.Applications)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Applications_JobPositions");
        });

        modelBuilder.Entity<ApplicationReview>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Applicat__3214EC0762D82E31");

            entity.Property(e => e.ReviewedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Application).WithMany(p => p.ApplicationReviews).HasConstraintName("FK_Reviews_Applications");

            entity.HasOne(d => d.ReviewerNavigation).WithMany(p => p.ApplicationReviews)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_Users");
        });

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
        });

        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Candidat__3214EC07AD887B27");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.User).WithOne(p => p.Candidate)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Candidates_Users");
        });

        modelBuilder.Entity<CandidateEducation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Candidat__3214EC07E9A1B2C4");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsCurrentlyEnrolled).HasDefaultValue(false);

            entity.HasOne(d => d.Candidate).WithMany(p => p.CandidateEducations)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CandidateEducation_Candidates");
        });

        modelBuilder.Entity<CandidateSkill>(entity =>
        {
            entity.HasKey(e => new { e.CandidateId, e.SkillId }).HasName("PK__Candidat__B2A99284B16B776A");

            entity.HasOne(d => d.Candidate).WithMany(p => p.CandidateSkills).HasConstraintName("FK_CandidateSkills_Candidates");

            entity.HasOne(d => d.Skill).WithMany(p => p.CandidateSkills).HasConstraintName("FK_CandidateSkills_Skills");
        });

        modelBuilder.Entity<Interview>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Intervie__3214EC07F99FD832");

            entity.HasOne(d => d.Application).WithMany(p => p.Interviews)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Interviews_Applications");

            entity.HasOne(d => d.Candidate).WithMany(p => p.Interviews)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Interviews_Candidates");

            entity.HasOne(d => d.Interviewer).WithMany(p => p.Interviews)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Interviews_Users");
        });

        modelBuilder.Entity<JobPosition>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__JobPosit__3214EC07D49C1AEB");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.IsOpen).HasDefaultValue(true);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.JobPositions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_JobPositions_Users");
        });

        modelBuilder.Entity<JobPositionSkill>(entity =>
        {
            entity.HasKey(e => new { e.JobPositionId, e.SkillId }).HasName("PK__JobPosit__5A6F77C52482A61F");

            entity.Property(e => e.IsRequired).HasDefaultValue(true);

            entity.HasOne(d => d.JobPosition).WithMany(p => p.JobPositionSkills).HasConstraintName("FK_JobPositionSkills_JobPositions");

            entity.HasOne(d => d.Skill).WithMany(p => p.JobPositionSkills).HasConstraintName("FK_JobPositionSkills_Skills");
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Skills__3214EC074BA510FB");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
