using System.ComponentModel.DataAnnotations;

public class RegistroVista
{
    [Required(ErrorMessage = "Escribe tu nombre")]
    [StringLength(60)]
    public string Nombre { get; set; } = "";

    [Required(ErrorMessage = "Elige un nombre de usuario")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "El usuario debe tener entre 3 y 30 caracteres")]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "Escribe una contraseña")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener mínimo 6 caracteres")]
    [DataType(DataType.Password)]
    public string Clave { get; set; } = "";

    [Compare("Clave", ErrorMessage = "Las contraseñas no coinciden")]
    [DataType(DataType.Password)]
    public string ConfirmarClave { get; set; } = "";
}