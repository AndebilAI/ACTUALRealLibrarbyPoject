using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Models;
using RealLibrarbyPoject.Services;

namespace RealLibrarbyPoject.Data;

public class LibraryContext : IdentityDbContext<IdentityUser>
{
    public LibraryContext(DbContextOptions<LibraryContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Book>(book =>
        {
            book.Property(b => b.Title).HasMaxLength(BookService.MaxTitleLength);
            book.Property(b => b.Author).HasMaxLength(BookService.MaxAuthorLength);
            book.Property(b => b.Genre).HasMaxLength(BookService.MaxGenreLength);
            book.Property(b => b.Isbn).HasMaxLength(13);
            book.Property(b => b.IsbnKey).HasMaxLength(13);
            // Unique among books that are not deleted
            book.HasIndex(b => b.IsbnKey).IsUnique()
                .HasFilter("\"IsDeleted\" = false AND \"IsbnKey\" <> ''");
        });

        builder.Entity<Loan>().HasOne<Book>().WithMany()
            .HasForeignKey(l => l.BookId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Reservation>().HasOne<Book>().WithMany()
            .HasForeignKey(r => r.BookId).OnDelete(DeleteBehavior.Restrict);
    }
}
