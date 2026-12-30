
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ShamsTech.Models;
using ShamsTech.Models.Lookups;

namespace ShamsTech.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    // Main Tables
    public DbSet<CustomerProfile> CustomerProfiles => Set<CustomerProfile>();
    public DbSet<Company> Companies => Set<Company>();

    public DbSet<EnergyCompanyProfile> EnergyCompanyProfiles => Set<EnergyCompanyProfile>();
    public DbSet<SupplierProfile> SupplierProfiles => Set<SupplierProfile>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<RequestAttachment> RequestAttachments => Set<RequestAttachment>();
    public DbSet<ServiceOffer> ServiceOffers => Set<ServiceOffer>();
    public DbSet<ServiceTracking> ServiceTrackings => Set<ServiceTracking>();
    public DbSet<UsedListing> UsedListings => Set<UsedListing>();
    public DbSet<UsedListingImage> UsedListingImages => Set<UsedListingImage>();
    public DbSet<ListingPayment> ListingPayments => Set<ListingPayment>();
    public DbSet<JobPost> JobPosts => Set<JobPost>();
    public DbSet<TenderLink> TenderLinks => Set<TenderLink>();
    public DbSet<AIDiagnosticSession> AIDiagnosticSessions => Set<AIDiagnosticSession>();
    public DbSet<WeatherRecord> WeatherRecords => Set<WeatherRecord>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<CompanySubscription> CompanySubscriptions => Set<CompanySubscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();

    public DbSet<CompanyEvaluation> CompanyEvaluations => Set<CompanyEvaluation>();
    public DbSet<Notification> Notifications => Set<Notification>();

    // Lookup Tables
    public DbSet<CompanyStatus> CompanyStatuses => Set<CompanyStatus>();
    public DbSet<RequestType> RequestTypes => Set<RequestType>();
    public DbSet<ServiceRequestStatus> ServiceRequestStatuses => Set<ServiceRequestStatus>();
    public DbSet<OfferStatus> OfferStatuses => Set<OfferStatus>();
    public DbSet<TrackingStatus> TrackingStatuses => Set<TrackingStatus>();
    public DbSet<TrackingStep> TrackingSteps { get; set; }
    public DbSet<ItemCondition> ItemConditions => Set<ItemCondition>();
    public DbSet<ListingStatus> ListingStatuses => Set<ListingStatus>();
    public DbSet<PaymentStatus> PaymentStatuses => Set<PaymentStatus>();
    public DbSet<JobType> JobTypes => Set<JobType>();
    public DbSet<SubscriptionStatus> SubscriptionStatuses => Set<SubscriptionStatus>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Identity User relationships
        b.Entity<CustomerProfile>()
            .HasIndex(x => x.UserId).IsUnique();

        b.Entity<CustomerProfile>()
            .HasOne(x => x.User)
            .WithOne(x => x.CustomerProfile)
            .HasForeignKey<CustomerProfile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Company>()
            .HasIndex(x => x.UserId).IsUnique();

        b.Entity<Company>()
            .HasOne(x => x.User)
            .WithOne(x => x.Company)
            .HasForeignKey<Company>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Company>()
            .HasOne(x => x.Approver)
            .WithMany(x => x.ApprovedCompanies)
            .HasForeignKey(x => x.ApprovedBy)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<Notification>()
            .HasOne(x => x.User)
            .WithMany(x => x.Notifications)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<Notification>()
            .HasIndex(x => new { x.UserId, x.IsRead, x.CreatedAt });

        b.Entity<Notification>()
            .HasIndex(x => new { x.UserId, x.EventKey })
            .IsUnique()
            .HasFilter("[EventKey] IS NOT NULL");

        b.Entity<Notification>()
            .Property(x => x.EventKey)
            .HasMaxLength(180);

        b.Entity<Notification>()
            .Property(x => x.IsRead)
            .HasDefaultValue(false);

        b.Entity<Notification>()
            .Property(x => x.CreatedAt)
            .HasDefaultValueSql("GETUTCDATE()");

        // Company
        b.Entity<Company>()
            .HasIndex(x => x.RegistrationNumber).IsUnique();

        b.Entity<Company>()
            .HasOne(x => x.Status)
            .WithMany(x => x.Companies)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<EnergyCompanyProfile>()
            .HasKey(x => x.CompanyId);

        b.Entity<EnergyCompanyProfile>()
            .HasOne(x => x.Company)
            .WithOne(x => x.EnergyCompanyProfile)
            .HasForeignKey<EnergyCompanyProfile>(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<SupplierProfile>()
            .HasKey(x => x.CompanyId);

        b.Entity<SupplierProfile>()
            .HasOne(x => x.Company)
            .WithOne(x => x.SupplierProfile)
            .HasForeignKey<SupplierProfile>(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        // Service Request
        b.Entity<ServiceRequest>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.ServiceRequests)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceRequest>()
            .HasOne(x => x.RequestType)
            .WithMany(x => x.ServiceRequests)
            .HasForeignKey(x => x.RequestTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceRequest>()
            .HasOne(x => x.Status)
            .WithMany(x => x.ServiceRequests)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceRequest>()
            .Property(x => x.CreatedAt)
            .HasDefaultValueSql("GETDATE()");


        // Company Evaluations
        b.Entity<CompanyEvaluation>()
            .HasOne(x => x.Customer)
            .WithMany()
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<CompanyEvaluation>()
            .HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<CompanyEvaluation>()
            .HasOne(x => x.Request)
            .WithMany()
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        // One evaluation per service request
        b.Entity<CompanyEvaluation>()
            .HasIndex(x => x.RequestId)
            .IsUnique();



        // Request Attachment: one attachment record per request
        b.Entity<RequestAttachment>()
            .HasIndex(x => x.RequestId).IsUnique();

        b.Entity<RequestAttachment>()
            .HasOne(x => x.Request)
            .WithOne(x => x.Attachment)
            .HasForeignKey<RequestAttachment>(x => x.RequestId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<RequestAttachment>()
            .Property(x => x.CreatedAt)
            .HasDefaultValueSql("GETDATE()");

        // Service Offers
        b.Entity<ServiceOffer>()
            .HasOne(x => x.Request)
            .WithMany(x => x.Offers)
            .HasForeignKey(x => x.RequestId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceOffer>()
            .HasOne(x => x.Company)
            .WithMany(x => x.ServiceOffers)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceOffer>()
            .HasOne(x => x.Status)
            .WithMany(x => x.ServiceOffers)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceOffer>()
            .Property(x => x.CreatedAt)
            .HasDefaultValueSql("GETDATE()");

        // Only one accepted offer per request
        b.Entity<ServiceOffer>()
            .HasIndex(x => x.RequestId)
            .IsUnique()
            .HasFilter("[StatusId] = 2");

        // Service Tracking
        b.Entity<ServiceTracking>()
            .HasIndex(x => new { x.OfferId, x.StepOrder })
            .IsUnique();

        b.Entity<ServiceTracking>()
            .HasOne(x => x.Offer)
            .WithMany(x => x.TrackingSteps)
            .HasForeignKey(x => x.OfferId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<ServiceTracking>()
            .HasOne(x => x.Status)
            .WithMany(x => x.ServiceTrackings)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ServiceTracking>()
            .Property(x => x.UpdatedAt)
            .HasDefaultValueSql("GETDATE()");

        // Used Listings
        b.Entity<UsedListing>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.UsedListings)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<UsedListing>()
            .HasOne(x => x.Company)
            .WithMany()
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<UsedListing>()
            .HasOne(x => x.ItemCondition)
            .WithMany(x => x.UsedListings)
            .HasForeignKey(x => x.ItemConditionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<UsedListing>()
            .HasOne(x => x.Status)
            .WithMany(x => x.UsedListings)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<UsedListing>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_UsedListings_OneOwner",
                "(CustomerId IS NOT NULL AND CompanyId IS NULL) OR (CustomerId IS NULL AND CompanyId IS NOT NULL)"));

        b.Entity<UsedListing>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_UsedListings_Price",
                "Price >= 0 AND CommissionAmount >= 0 AND (UsageYears IS NULL OR UsageYears >= 0)"));

        b.Entity<UsedListing>()
            .Property(x => x.HasWarranty).HasDefaultValue(false);

        b.Entity<UsedListing>()
            .Property(x => x.IsFreeListing).HasDefaultValue(false);

        b.Entity<UsedListing>()
            .Property(x => x.CommissionAmount).HasDefaultValue(0m);

        b.Entity<UsedListing>()
            .Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

        // Listing Images
        b.Entity<UsedListingImage>()
            .HasOne(x => x.Listing)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Cascade);

        // Listing Payments
        b.Entity<ListingPayment>()
            .HasOne(x => x.Listing)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.ListingId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<ListingPayment>()
            .HasOne(x => x.PaymentStatus)
            .WithMany(x => x.ListingPayments)
            .HasForeignKey(x => x.PaymentStatusId)
            .OnDelete(DeleteBehavior.Restrict);

        // Job Posts
        b.Entity<JobPost>()
            .HasOne(x => x.Company)
            .WithMany(x => x.JobPosts)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<JobPost>()
            .HasOne(x => x.JobType)
            .WithMany(x => x.JobPosts)
            .HasForeignKey(x => x.JobTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<JobPost>()
            .Property(x => x.CreatedAt)
            .HasDefaultValueSql("GETDATE()");

        // Tender Links
        b.Entity<TenderLink>()
            .Property(x => x.IsActive).HasDefaultValue(true);

        b.Entity<TenderLink>()
            .Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

        // AI Diagnostic Sessions
        b.Entity<AIDiagnosticSession>()
            .HasOne(x => x.Customer)
            .WithMany(x => x.AIDiagnosticSessions)
            .HasForeignKey(x => x.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<AIDiagnosticSession>()
            .HasOne(x => x.RecommendServiceType)
            .WithMany(x => x.DiagnosticSessions)
            .HasForeignKey(x => x.RecommendServiceTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<AIDiagnosticSession>()
            .Property(x => x.CreatedAt).HasDefaultValueSql("GETDATE()");

        // Weather
        b.Entity<WeatherRecord>()
            .Property(x => x.RecordedAt).HasDefaultValueSql("GETDATE()");

        // Subscription Plans
        b.Entity<SubscriptionPlan>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_SubscriptionPlans_Values",
                "DurationMonths > 0 AND Price >= 0"));

        // Company Subscriptions
        b.Entity<CompanySubscription>()
            .HasOne(x => x.Company)
            .WithMany(x => x.CompanySubscriptions)
            .HasForeignKey(x => x.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<CompanySubscription>()
            .HasOne(x => x.Plan)
            .WithMany(x => x.CompanySubscriptions)
            .HasForeignKey(x => x.PlanId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<CompanySubscription>()
            .HasOne(x => x.Status)
            .WithMany(x => x.CompanySubscriptions)
            .HasForeignKey(x => x.StatusId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<CompanySubscription>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CompanySubscriptions_Dates",
                "EndDate > StartDate"));

        // Subscription Payments
        b.Entity<SubscriptionPayment>()
            .HasOne(x => x.Subscription)
            .WithMany(x => x.Payments)
            .HasForeignKey(x => x.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        b.Entity<SubscriptionPayment>()
            .HasOne(x => x.PaymentStatus)
            .WithMany(x => x.SubscriptionPayments)
            .HasForeignKey(x => x.PaymentStatusId)
            .OnDelete(DeleteBehavior.Restrict);

        // Lookup Seed Data
        SeedLookupData(b);

        // Default values for statuses

        b.Entity<Company>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<ServiceRequest>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<ServiceOffer>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<ServiceTracking>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<UsedListing>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<ListingPayment>()
            .Property(x => x.PaymentStatusId)
            .HasDefaultValue(1);

        b.Entity<CompanySubscription>()
            .Property(x => x.StatusId)
            .HasDefaultValue(1);

        b.Entity<SubscriptionPayment>()
            .Property(x => x.PaymentStatusId)
            .HasDefaultValue(1);

    }

    private static void SeedLookupData(ModelBuilder b)
    {
        b.Entity<CompanyStatus>().HasData(
            new CompanyStatus { Id = 1, Name = "Pending" },
            new CompanyStatus { Id = 2, Name = "Approved" },
            new CompanyStatus { Id = 3, Name = "Rejected" }
        );

        b.Entity<RequestType>().HasData(
            new RequestType { Id = 1, Name = "Installation" },
            new RequestType { Id = 2, Name = "Maintenance" },
            new RequestType { Id = 3, Name = "Cleaning" },
            new RequestType { Id = 4, Name = "Other" }
        );

        b.Entity<ServiceRequestStatus>().HasData(
            new ServiceRequestStatus { Id = 1, Name = "Pending" },
            new ServiceRequestStatus { Id = 2, Name = "OffersReceived" },
            new ServiceRequestStatus { Id = 3, Name = "Accepted" },
            new ServiceRequestStatus { Id = 4, Name = "InProgress" },
            new ServiceRequestStatus { Id = 5, Name = "Completed" },
            new ServiceRequestStatus { Id = 6, Name = "Cancelled" }
        );

        b.Entity<OfferStatus>().HasData(
            new OfferStatus { Id = 1, Name = "Pending" },
            new OfferStatus { Id = 2, Name = "Accepted" },
            new OfferStatus { Id = 3, Name = "Rejected" },
            new OfferStatus { Id = 4, Name = "Withdrawn" }
        );

        b.Entity<TrackingStatus>().HasData(
            new TrackingStatus { Id = 1, Name = "Pending" },
            new TrackingStatus { Id = 2, Name = "InProgress" },
            new TrackingStatus { Id = 3, Name = "Completed" }
        );

        b.Entity<ItemCondition>().HasData(
            new ItemCondition { Id = 1, Name = "Good" },
            new ItemCondition { Id = 2, Name = "LikeNew" },
            new ItemCondition { Id = 3, Name = "Excellent" }
        );
        b.Entity<ListingStatus>().HasData(
            new ListingStatus { Id = 1, Name = "PendingPayment" },
            new ListingStatus { Id = 2, Name = "Published" },
            new ListingStatus { Id = 3, Name = "Rejected" },
            new ListingStatus { Id = 4, Name = "Sold" },
            new ListingStatus { Id = 5, Name = "Deleted" }
        );

        b.Entity<PaymentStatus>().HasData(
            new PaymentStatus { Id = 1, Name = "Pending" },
            new PaymentStatus { Id = 2, Name = "Successful" },
            new PaymentStatus { Id = 3, Name = "Failed" }
        );

        b.Entity<JobType>().HasData(
            new JobType { Id = 1, Name = "FullTime" },
            new JobType { Id = 2, Name = "PartTime" },
            new JobType { Id = 3, Name = "Internship" }
        );

        b.Entity<SubscriptionStatus>().HasData(
            new SubscriptionStatus { Id = 1, Name = "Pending" },
            new SubscriptionStatus { Id = 2, Name = "Active" },
            new SubscriptionStatus { Id = 3, Name = "Expired" },
            new SubscriptionStatus { Id = 4, Name = "Cancelled" }
        );
    }
}
