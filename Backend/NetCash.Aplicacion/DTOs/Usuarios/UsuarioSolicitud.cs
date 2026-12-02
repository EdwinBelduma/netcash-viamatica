using System.ComponentModel.DataAnnotations;

namespace NetCash.Aplicacion.DTOs.Usuarios;

public class UsuarioSolicitud
{
    // ==========================================
    // NOMBRE DE USUARIO
    // ==========================================

    [Required(
        ErrorMessage = "El nombre de usuario es obligatorio.")]

    [StringLength(
        20,
        MinimumLength = 8,
        ErrorMessage = "El nombre de usuario debe tener entre 8 y 20 caracteres.")]

    [RegularExpression(
        @"\A(?=.*[a-zA-Z])(?=.*[0-9])[a-zA-Z0-9]{8,20}\z",
        ErrorMessage = "El nombre de usuario debe contener letras y números, sin espacios ni caracteres especiales.")]

    public string NombreUsuario { get; set; } = string.Empty;

    // ==========================================
    // NOMBRES
    // ==========================================

    [Required(
        ErrorMessage = "Los nombres son obligatorios.")]

    [StringLength(
        100,
        ErrorMessage = "Los nombres no pueden superar los 100 caracteres.")]

    public string Nombres { get; set; } = string.Empty;

    // ==========================================
    // APELLIDOS
    // ==========================================

    [Required(
        ErrorMessage = "Los apellidos son obligatorios.")]

    [StringLength(
        100,
        ErrorMessage = "Los apellidos no pueden superar los 100 caracteres.")]

    public string Apellidos { get; set; } = string.Empty;

    // ==========================================
    // IDENTIFICACION
    // ==========================================

    [Required(
        ErrorMessage = "La identificación es obligatoria.")]

    [RegularExpression(
        @"\A[0-9]{10}\z",
        ErrorMessage = "La identificación debe contener exactamente 10 dígitos.")]

    public string Identificacion { get; set; } = string.Empty;

    // ==========================================
    // CORREO ELECTRONICO
    // ==========================================

    [Required(
        ErrorMessage = "El correo electrónico es obligatorio.")]

    [EmailAddress(
        ErrorMessage = "El correo electrónico no tiene un formato válido.")]

    [StringLength(
        120,
        ErrorMessage = "El correo electrónico no puede superar los 120 caracteres.")]

    public string Correo { get; set; } = string.Empty;

    // ==========================================
    // CONTRASENA
    // ==========================================

    [Required(
        ErrorMessage = "La contraseña es obligatoria.")]

    [StringLength(
        30,
        MinimumLength = 8,
        ErrorMessage = "La contraseña debe tener entre 8 y 30 caracteres.")]

    [RegularExpression(
        @"\A(?=.*[A-Z])(?=.*[0-9]).{8,30}\z",
        ErrorMessage = "La contraseña debe contener al menos una letra mayúscula y un número.")]

    public string Contrasena { get; set; } = string.Empty;

    // ==========================================
    // ROL DEL USUARIO
    // ==========================================

    [Range(
        1,
        int.MaxValue,
        ErrorMessage = "Debe seleccionar un rol válido.")]

    public int RolId { get; set; }
}