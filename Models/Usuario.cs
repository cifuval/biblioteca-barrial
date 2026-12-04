public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string NombreUsuario { get; set; } = "";
    public string ClaveHash { get; set; } = "";
    public string CodigoRecuperacionHash { get; set; } = "";
    public bool EsAdmin { get; set; }
    public int IntentosFallidos { get; set; }
    public DateTime? BloqueadoHasta { get; set; }
    public List<Libro> Libros { get; set; } = new();
    public List<Prestamo> Prestamos { get; set; } = new();
}