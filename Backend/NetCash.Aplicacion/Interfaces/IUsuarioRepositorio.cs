using NetCash.Dominio.Entidades;

namespace NetCash.Aplicacion.Interfaces;

public interface IUsuarioRepositorio
{
    Task<List<Usuario>> ObtenerTodosAsync();

    Task<Usuario?> ObtenerPorIdAsync(int id);

    Task<Usuario?> ObtenerResponsableAsync(int id);

    Task<Rol?> ObtenerRolPorIdAsync(int rolId);

    Task<bool> ExisteNombreUsuarioAsync(
        string nombreUsuario);

    Task<List<Usuario>> ObtenerParaValidarDuplicadosAsync(
        int? excluirId = null);

    Task<int> ContarAdministradoresActivosAsync();

    Task AgregarAsync(Usuario usuario);

    Task GuardarCambiosAsync();
}