using AssignmentWebApp.Models;
using Microsoft.EntityFrameworkCore;

namespace AssignmentWebApp.Data;

public class AppDbContext : DbContext
{
    public DbSet<BoardState> BoardStates => Set<BoardState>();
    public DbSet<ContentIdea> ContentIdeas => Set<ContentIdea>();
    public DbSet<ProductionTask> ProductionTasks => Set<ProductionTask>();
    public DbSet<IdeaNote> IdeaNotes => Set<IdeaNote>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketUser> TicketUsers => Set<TicketUser>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketActivity> TicketActivities => Set<TicketActivity>();
    public DbSet<TicketWatch> TicketWatches => Set<TicketWatch>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Mention> Mentions => Set<Mention>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BoardState>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.Property(e => e.CompletedJson).HasColumnType("TEXT");
            entity.Property(e => e.NotesJson).HasColumnType("TEXT");
            entity.Property(e => e.CollapsedJson).HasColumnType("TEXT");
        });

        modelBuilder.Entity<ContentIdea>(entity =>
        {
            entity.Property(e => e.Title).IsRequired();
            entity.Property(e => e.Channel).IsRequired();
            entity.Property(e => e.Stage).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<ProductionTask>(entity =>
        {
            entity.HasOne(e => e.Idea)
                .WithMany(e => e.Tasks)
                .HasForeignKey(e => e.IdeaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<IdeaNote>(entity =>
        {
            entity.HasOne(e => e.Idea)
                .WithMany(e => e.Notes)
                .HasForeignKey(e => e.IdeaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TicketUser>(entity =>
        {
            entity.Property(e => e.Username).IsRequired();
            entity.Property(e => e.Color).IsRequired();
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.Property(e => e.Title).IsRequired();
            entity.Property(e => e.CreatedBy).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasIndex(e => e.TicketNumber).IsUnique();
        });

        modelBuilder.Entity<TicketComment>(entity =>
        {
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.AuthorUsername).IsRequired();
            entity.Property(e => e.AuthorColor).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(e => e.Ticket)
                .WithMany(t => t.Comments)
                .HasForeignKey(e => e.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.ParentComment)
                .WithMany(e => e.Replies)
                .HasForeignKey(e => e.ParentCommentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TicketActivity>(entity =>
        {
            entity.Property(e => e.ActorUsername).IsRequired();
            entity.Property(e => e.Action).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.HasOne(e => e.Ticket)
                .WithMany(t => t.Activities)
                .HasForeignKey(e => e.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TicketWatch>(entity =>
        {
            entity.HasOne(e => e.Ticket)
                .WithMany(t => t.Watches)
                .HasForeignKey(e => e.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.TicketId, e.UserId }).IsUnique();
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(e => e.Username).IsRequired();
            entity.Property(e => e.Title).IsRequired();
            entity.Property(e => e.Body).IsRequired();
            entity.Property(e => e.Type).IsRequired();
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Mention>(entity =>
        {
            entity.Property(e => e.MentionedUsername).IsRequired();
            entity.HasOne(e => e.Comment)
                .WithMany(c => c.Mentions)
                .HasForeignKey(e => e.CommentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
