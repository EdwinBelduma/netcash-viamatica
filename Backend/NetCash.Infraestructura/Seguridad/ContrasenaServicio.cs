using Microsoft.AspNetCore.Identity;
using NetCash.Aplicacion.Interfaces;
using NetCash.Dominio.Entidades;

namespace NetCash.Infraestructura.Seguridad;

public class ContrasenaServicio : IContrasenaServicio
{
    private readonly PasswordHasher<Usuario> _passwordHasher;

    public ContrasenaServicio()
    {
        _passwordHasher = new PasswordHasher<Usuario>();
    }

    // ==========================================
    // GENERAR HASH DE CONTRASENA
    // ==========================================

    public string GenerarHash(
        Usuario usuario,
        string contrasena)
    {
        ArgumentNullException.ThrowIfNull(usuario);
        ArgumentException.ThrowIfNullOrWhiteSpace(contrasena);

        return _passwordHasher.HashPassword(
            usuario,
            contrasena);
    }

    // ==========================================
    // VERIFICAR CONTRASENA
    // ==========================================

    public bool Verificar(
        Usuario usuario,
        string hash,
        string contrasena)
    {
        if (usuario is null ||
            string.IsNullOrWhiteSpace(hash) ||
            string.IsNullOrWhiteSpace(contrasena))
        {
            return false;
        }

        var resultado =
            _passwordHasher.VerifyHashedPassword(
                usuario,
                hash,
                contrasena);

        return resultado ==
                   PasswordVerificationResult.Success ||
               resultado ==
                   PasswordVerificationResult.SuccessRehashNeeded;
    }

    // ==========================================
    // VERIFICAR SI EL HASH REQUIERE ACTUALIZACION
    // ==========================================

    public bool RequiereActualizacion(
        Usuario usuario,
        string hash,
        string contrasena)
    {
        if (usuario is null ||
            string.IsNullOrWhiteSpace(hash) ||
            string.IsNullOrWhiteSpace(contrasena))
        {
            return false;
        }

        var resultado =
            _passwordHasher.VerifyHashedPassword(
                usuario,
                hash,
                contrasena);

        return resultado ==
            PasswordVerificationResult.SuccessRehashNeeded;
    }
}