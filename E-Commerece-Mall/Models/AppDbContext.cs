using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace E_Commerece_Mall.Models

{
    public class AppDbContext : IdentityDbContext<ApplicationUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Store> Stores { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<Offer> Offers { get; set; }
       public  DbSet<ShoppingCart>shoppingCarts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }


        // ✅ New DbSets
        public DbSet<Vendor> Vendors { get; set; }
        public DbSet<Commission> Commissions { get; set; }
        public DbSet<StoreKeyword> StoreKeywords { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ApplicationUser ↔ Store (one-to-one)
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(a => a.Store)
                .WithOne(s => s.Owner)
                .HasForeignKey<Store>(s => s.OwnerID);

            modelBuilder.Entity<Product>(entity =>
            {
                entity.Property(p => p.Price).HasPrecision(18, 2);
                entity.Property(p => p.Discount).HasPrecision(18, 2);
            });

            modelBuilder.Entity<OrderItem>(entity =>
            {
                entity.Property(o => o.PriceAtTime).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Order>(entity =>
            {
                entity.Property(o => o.TotalAmount).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Offer>(entity =>
            {
                entity.Property(o => o.NewPrice).HasPrecision(18, 2);
            });

            // Optional: Precision for Commission if needed
            modelBuilder.Entity<Commission>(entity =>
            {
                entity.Property(c => c.Percentage).HasPrecision(5, 2);
            });

             modelBuilder.Entity<StoreKeyword>()
                .HasOne(sk => sk.Store)
                .WithMany(s => s.Keywords)
                .HasForeignKey(sk => sk.StoreID)
                .OnDelete(DeleteBehavior.Cascade);

            // PasswordResetToken configuration
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.HasIndex(e => e.Email);
                entity.HasIndex(e => e.Token);
                entity.Property(e => e.Token).HasMaxLength(100);
            });
        }
    }
}
