using System.ComponentModel.DataAnnotations;

namespace PoliCroupier.Servicios;

public sealed class DatosRegistro
{
    [Range(1, 3, ErrorMessage = "Selecciona una modalidad comercial.")]
    public byte Modalidad { get; set; }

    [Required(ErrorMessage = "Escribe tu nombre ficticio."), StringLength(60)]
    public string Nombre { get; set; } = "";

    [Required, StringLength(45)]
    public string ApellidoPaterno { get; set; } = "";

    [StringLength(45)]
    public string? ApellidoMaterno { get; set; }

    [Required]
    public DateOnly? Nacimiento { get; set; }

    [Required, RegularExpression(@"[A-Za-z0-9._-]{3,40}")]
    public string NombreUsuario { get; set; } = "";

    public bool PresentarIdentidad { get; set; }
    public IFormFile? IdentificacionDemo { get; set; }
    public IFormFile? ComprobanteDemo { get; set; }

    [Required(ErrorMessage = "Escribe tu correo."), EmailAddress, StringLength(256)]
    public string Correo { get; set; } = "";

    [Required(ErrorMessage = "Escribe una contraseña."), StringLength(128, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string Contrasena { get; set; } = "";

    [Required, Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas deben coincidir.")]
    [DataType(DataType.Password)]
    public string Confirmacion { get; set; } = "";
}
