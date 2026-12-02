using NetCash.Dominio.Entidades;

namespace NetCash.Aplicacion.Interfaces;

public interface IContrasenaServicio
{
    string GenerarHash(
        Usuario usuario,
        string contrasena);

    bool Verificar(
        Usuario usuario,
        string hash,
        string contrasena);

    bool RequiereActualizacion(
        Usuario usuario,
        string hash,
        string contrasena);
}