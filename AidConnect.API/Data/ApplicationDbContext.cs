
using AidConnect.API.Models;
using Microsoft.EntityFrameworkCore;

namespace AidConnect.API.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<CitizenProfile> CitizenProfiles { get; set; }
        public DbSet<AidRequestHistory> AidRequestHistories { get; set; }
        public DbSet<AidRequestFeedback> AidRequestFeedback { get; set; }
        public DbSet<Organization> Organizations { get; set; }
        public DbSet<PartnerAssistanceOffer> PartnerAssistanceOffers { get; set; }
        public DbSet<Disaster> Disasters { get; set; }
        public DbSet<Shelter> Shelters { get; set; }
        public DbSet<Volunteer> Volunteers { get; set; }
        public DbSet<VolunteerTask> VolunteerTasks { get; set; }
        public DbSet<VolunteerAvailability> VolunteerAvailabilities { get; set; }
        public DbSet<AidRequest> AidRequests { get; set; }
        public DbSet<AidRequestItem> AidRequestItems { get; set; }
        public DbSet<Resource> Resources { get; set; }
        public DbSet<ResourceAllocation> ResourceAllocations { get; set; }
        public DbSet<Notification> Notifications { get; set; }
        public DbSet<AIRecommendation> AIRecommendations { get; set; }
        public DbSet<ShelterRegistration> ShelterRegistrations { get; set; }
        public DbSet<Donor> Donors { get; set; }
        public DbSet<Donation> Donations { get; set; }
        public DbSet<DonationAllocation> DonationAllocations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<CitizenProfile>()
                .HasIndex(p => p.UserId).IsUnique();
            modelBuilder.Entity<CitizenProfile>()
                .HasOne<User>().WithOne().HasForeignKey<CitizenProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AidRequestHistory>()
                .HasIndex(h => new { h.AidRequestId, h.CreatedAt });
            modelBuilder.Entity<AidRequestHistory>()
                .HasOne<AidRequest>().WithMany().HasForeignKey(h => h.AidRequestId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AidRequestFeedback>()
                .HasIndex(f => f.AidRequestId).IsUnique();
            modelBuilder.Entity<AidRequestFeedback>()
                .HasOne<AidRequest>().WithMany().HasForeignKey(f => f.AidRequestId)
                .OnDelete(DeleteBehavior.Cascade);
            modelBuilder.Entity<AidRequestFeedback>()
                .HasOne<User>().WithMany().HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Partner officers belong to an organisation; preserve historical users if an organisation is removed.
            modelBuilder.Entity<User>()
                .HasOne(u => u.Organization)
                .WithMany(o => o.Users)
                .HasForeignKey(u => u.OrganizationId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PartnerAssistanceOffer>()
                .HasOne(o => o.Organization)
                .WithMany(org => org.AssistanceOffers)
                .HasForeignKey(o => o.OrganizationId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PartnerAssistanceOffer>()
                .HasOne(o => o.SubmittedByUser)
                .WithMany()
                .HasForeignKey(o => o.SubmittedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Donation precision
            modelBuilder.Entity<Donation>()
                .Property(d => d.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<Donation>()
                .Property(d => d.Quantity)
                .HasPrecision(18, 2);

            modelBuilder.Entity<DonationAllocation>()
                .Property(d => d.AmountAllocated)
                .HasPrecision(18, 2);

            modelBuilder.Entity<DonationAllocation>()
                .Property(d => d.QuantityAllocated)
                .HasPrecision(18, 2);

            // One AidRequest can have many AidRequestItems
            modelBuilder.Entity<AidRequestItem>()
                .HasOne(i => i.AidRequest)
                .WithMany(a => a.Items)
                .HasForeignKey(i => i.AidRequestId)
                .OnDelete(DeleteBehavior.Cascade);

            // One Resource can be used in many AidRequestItems
            modelBuilder.Entity<AidRequestItem>()
                .HasOne(i => i.Resource)
                .WithMany()
                .HasForeignKey(i => i.ResourceId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
