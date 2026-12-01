public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string NombreUsuario { get; set; } = "";
    public string ClaveHash { get; set; } = "";
    public List<Libro> Libros { get; set; } = new();
}