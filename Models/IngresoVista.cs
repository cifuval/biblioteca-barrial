using System.ComponentModel.DataAnnotations;

public class IngresoVista
{
    [Required(ErrorMessage = "Escribe tu usuario")]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "Escribe tu contraseña")]
    [DataType(DataType.Password)]
    public string Clave { get; set; } = "";

    public string? Volver { get; set; }
}