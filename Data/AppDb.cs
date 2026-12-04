using Microsoft.EntityFrameworkCore;

public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> opciones) : base(opciones)
    {
    }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Libro> Libros => Set<Libro>();
    public DbSet<Prestamo> Prestamos => Set<Prestamo>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.Entity<Usuario>().HasIndex(u => u.NombreUsuario).IsUnique();

        // Un libro solo puede tener un préstamo sin devolver.
        modelo.Entity<Prestamo>()
            .HasIndex(p => p.LibroId)
            .HasFilter("\"FechaDevolucion\" IS NULL")
            .IsUnique();
    }
}