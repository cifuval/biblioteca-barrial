public class PrestamosVista
{
    public bool EsAdmin { get; set; }
    public List<Prestamo> Todos { get; set; } = new();
    public List<Prestamo> Mios { get; set; } = new();
    public List<Prestamo> DeMisLibros { get; set; } = new();
}