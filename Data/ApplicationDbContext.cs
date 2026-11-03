using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace PetCare.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<VeterinarianProfile> VeterinarianProfiles => Set<VeterinarianProfile>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<MedicalAttachment> MedicalAttachments => Set<MedicalAttachment>();
    public DbSet<CareReminder> CareReminders => Set<CareReminder>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ConsultationMessage> ConsultationMessages => Set<ConsultationMessage>();
    public DbSet<CareArticle> CareArticles => Set<CareArticle>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<SupportTicketReply> SupportTicketReplies => Set<SupportTicketReply>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(120);
            e.HasOne(u => u.VeterinarianProfile).WithOne(v => v.User)
                .HasForeignKey<VeterinarianProfile>(v => v.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<VeterinarianProfile>(e =>
        {
            e.HasIndex(v => v.UserId).IsUnique();
            e.HasIndex(v => v.ApprovalStatus);
            e.Property(v => v.ApprovalStatus).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<VetAvailability>(e =>
        {
            e.HasOne(a => a.VeterinarianProfile).WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Pet>(e =>
        {
            e.HasOne(p => p.Owner).WithMany(u => u.Pets).HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(p => new { p.OwnerId, p.IsDeleted });
            e.Property(p => p.Species).HasConversion<string>().HasMaxLength(20);
            e.Property(p => p.Gender).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<MedicalRecord>(e =>
        {
            e.HasOne(m => m.Pet).WithMany(p => p.MedicalRecords).HasForeignKey(m => m.PetId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.CreatedBy).WithMany().HasForeignKey(m => m.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => new { m.PetId, m.RecordDate });
            e.Property(m => m.Type).HasConversion<string>().HasMaxLength(30);
        });

        b.Entity<MedicalAttachment>(e =>
        {
            e.HasOne(a => a.MedicalRecord).WithMany(m => m.Attachments).HasForeignKey(a => a.MedicalRecordId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<CareReminder>(e =>
        {
            e.HasOne(r => r.Pet).WithMany(p => p.Reminders).HasForeignKey(r => r.PetId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(r => new { r.Status, r.NotifyAtUtc });
            e.Property(r => r.Category).HasConversion<string>().HasMaxLength(30);
            e.Property(r => r.Recurrence).HasConversion<string>().HasMaxLength(20);
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Notification>(e =>
        {
            e.HasOne(n => n.Recipient).WithMany().HasForeignKey(n => n.RecipientUserId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(n => new { n.RecipientUserId, n.IsRead, n.CreatedAtUtc });
            e.HasIndex(n => n.DedupeKey).IsUnique().HasFilter("[DedupeKey] IS NOT NULL");
            e.Property(n => n.Type).HasConversion<string>().HasMaxLength(30);
        });

        b.Entity<Appointment>(e =>
        {
            e.HasOne(a => a.Pet).WithMany(p => p.Appointments).HasForeignKey(a => a.PetId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Owner).WithMany().HasForeignKey(a => a.OwnerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.VeterinarianProfile).WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianProfileId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(a => new { a.VeterinarianProfileId, a.ScheduledStartUtc });
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(30);
        });

        b.Entity<ConsultationMessage>(e =>
        {
            e.HasOne(m => m.Appointment).WithMany(a => a.Messages).HasForeignKey(m => m.AppointmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(m => m.Sender).WithMany().HasForeignKey(m => m.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(m => new { m.AppointmentId, m.SentAtUtc });
        });

        b.Entity<CareArticle>(e =>
        {
            e.HasIndex(a => a.Slug).IsUnique();
            e.HasOne(a => a.Author).WithMany().HasForeignKey(a => a.AuthorId).OnDelete(DeleteBehavior.Restrict);
            e.Property(a => a.TargetSpecies).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<Complaint>(e =>
        {
            e.HasOne(c => c.SubmittedBy).WithMany().HasForeignKey(c => c.SubmittedById).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.AgainstUser).WithMany().HasForeignKey(c => c.AgainstUserId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(c => c.ResolvedBy).WithMany().HasForeignKey(c => c.ResolvedById).OnDelete(DeleteBehavior.Restrict);
            e.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<SupportTicket>(e =>
        {
            e.HasOne(t => t.User).WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Restrict);
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<SupportTicketReply>(e =>
        {
            e.HasOne(r => r.Ticket).WithMany(t => t.Replies).HasForeignKey(r => r.TicketId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Author).WithMany().HasForeignKey(r => r.AuthorId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Announcement>(e =>
        {
            e.HasOne(a => a.CreatedBy).WithMany().HasForeignKey(a => a.CreatedById).OnDelete(DeleteBehavior.Restrict);
            e.Property(a => a.Audience).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<SystemSetting>(e => e.HasIndex(s => s.Key).IsUnique());
        b.Entity<AuditLog>(e => e.HasIndex(a => a.TimestampUtc));
    }
}
