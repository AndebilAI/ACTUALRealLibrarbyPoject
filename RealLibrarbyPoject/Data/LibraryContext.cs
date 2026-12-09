using Microsoft.EntityFrameworkCore;
using RealLibrarbyPoject.Models;

namespace RealLibrarbyPoject.Data;

public class LibraryContext : DbContext
{
    public LibraryContext(DbContextOptions<LibraryContext> options) : base(options) { }

    public DbSet<Book> Books => Set<Book>();
}