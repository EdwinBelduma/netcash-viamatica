using System.ComponentModel.DataAnnotations;

namespace NetCash.Aplicacion.DTOs.Usuarios;

public class UsuarioEstadoSolicitud
{
    [Range(
        2,
        4,
        ErrorMessage = "El estado debe ser Activo, Inactivo o Bloqueado.")]
    public int Estado { get; set; }
}