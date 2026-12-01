using System.ComponentModel.DataAnnotations;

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
}