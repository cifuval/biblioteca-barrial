using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Libro
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El título es obligatorio")]
    [StringLength(100, ErrorMessage = "El título admite hasta 100 caracteres")]
    public string Titulo { get; set; } = "";

    [Required(ErrorMessage = "El autor es obligatorio")]
    [StringLength(80, ErrorMessage = "El autor admite hasta 80 caracteres")]
    public string Autor { get; set; } = "";

    public bool Disponible { get; set; } = true;

    public int UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }

    public List<Prestamo> Prestamos { get; set; } = new();

    // El préstamo que está vigente (si lo hay). No se guarda en la base.
    [NotMapped]
    public Prestamo? PrestamoActivo => Prestamos.FirstOrDefault(p => p.FechaDevolucion == null);
}