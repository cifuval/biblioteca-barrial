public class Prestamo
{
    public int Id { get; set; }

    public int LibroId { get; set; }
    public Libro? Libro { get; set; }

    // Quien pide prestado el libro
    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public DateTime FechaPrestamo { get; set; }
    public DateTime FechaVencimiento { get; set; }
    public DateTime? FechaDevolucion { get; set; }
}