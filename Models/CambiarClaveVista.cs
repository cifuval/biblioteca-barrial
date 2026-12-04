using System.ComponentModel.DataAnnotations;

public class CambiarClaveVista
{
    [Required(ErrorMessage = "Escribe tu contraseña actual")]
    [DataType(DataType.Password)]
    public string ClaveActual { get; set; } = "";

    [Required(ErrorMessage = "Escribe la contraseña nueva")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener mínimo 6 caracteres")]
    [DataType(DataType.Password)]
    public string ClaveNueva { get; set; } = "";

    [Compare("ClaveNueva", ErrorMessage = "Las contraseñas no coinciden")]
    [DataType(DataType.Password)]
    public string ConfirmarClave { get; set; } = "";
}