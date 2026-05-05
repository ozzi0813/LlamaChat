using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AuthAPI.Models;

namespace AuthAPI.Data
{
    public class ApplicationDbContext : IdentityUserContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Chat> Chats { get; set; }
        public DbSet<ChatMessage> ChatMessages { get; set; }
        public DbSet<ChatUser> ChatUsers { get; set; }
        public DbSet<Contact> Contacts { get; set; }
        public DbSet<MessageRead> MessageReads { get; set; }
        public DbSet<FileAttachment> FileAttachments { get; set; }
        public DbSet<MessageTag> MessageTags { get; set; }
        public DbSet<HiddenMessage> HiddenMessages { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Chat>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(500);
                entity.Property(c => c.WallpaperPath).HasMaxLength(500);
            });

            builder.Entity<ChatMessage>(entity =>
            {
                entity.HasKey(cm => cm.Id);
                entity.Property(cm => cm.Content).HasMaxLength(1000);

                entity.HasOne(cm => cm.Chat)
                      .WithMany(c => c.Messages)
                      .HasForeignKey(cm => cm.ChatId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cm => cm.User)
                      .WithMany()
                      .HasForeignKey(cm => cm.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<ChatUser>(entity =>
            {
                entity.HasKey(cu => cu.Id);
                entity.Property(cu => cu.LastReadMessageId).IsRequired(false);

                entity.HasOne(cu => cu.Chat)
                      .WithMany(c => c.ChatUsers)
                      .HasForeignKey(cu => cu.ChatId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(cu => cu.User)
                      .WithMany()
                      .HasForeignKey(cu => cu.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(cu => new { cu.ChatId, cu.UserId }).IsUnique();
            });

            builder.Entity<MessageRead>(entity =>
            {
                entity.HasKey(mr => mr.Id);

                entity.HasOne(mr => mr.Message)
                      .WithMany(m => m.ReadBy)
                      .HasForeignKey(mr => mr.MessageId)
                      .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(mr => mr.User)
                      .WithMany()
                      .HasForeignKey(mr => mr.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(mr => new { mr.MessageId, mr.UserId }).IsUnique();
            });

            builder.Entity<Contact>(entity =>
            {
                entity.HasKey(c => c.Id);

                entity.HasOne(c => c.OwnerUser)
                      .WithMany()
                      .HasForeignKey(c => c.OwnerUserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(c => c.ContactUser)
                      .WithMany()
                      .HasForeignKey(c => c.ContactUserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(c => new { c.OwnerUserId, c.ContactUserId }).IsUnique();
            });

            builder.Entity<FileAttachment>(entity =>
            {
                entity.HasKey(f => f.Id);
                entity.HasOne(f => f.User)
                      .WithMany()
                      .HasForeignKey(f => f.UserId)
                      .OnDelete(DeleteBehavior.NoAction);

                entity.HasOne(f => f.Message)
                      .WithMany()
                      .HasForeignKey(f => f.MessageId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<MessageTag>(entity =>
            {
                entity.HasKey(mt => mt.Id);

                entity.HasOne(mt => mt.Message)
                      .WithMany(m => m.Tags)
                      .HasForeignKey(mt => mt.MessageId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(mt => mt.TaggedUser)
                      .WithMany()
                      .HasForeignKey(mt => mt.TaggedUserId)
                      .OnDelete(DeleteBehavior.NoAction);
            });

            builder.Entity<HiddenMessage>(entity =>
            {
                entity.HasKey(hm => hm.Id);

                entity.HasOne(hm => hm.Message)
                      .WithMany(m => m.HiddenFor)
                      .HasForeignKey(hm => hm.MessageId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(hm => hm.User)
                      .WithMany()
                      .HasForeignKey(hm => hm.UserId)
                      .OnDelete(DeleteBehavior.NoAction);
            });
        }
    }
}