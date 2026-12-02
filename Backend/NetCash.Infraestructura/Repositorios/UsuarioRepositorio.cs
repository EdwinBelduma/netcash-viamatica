using Microsoft.EntityFrameworkCore;
using NetCash.Aplicacion.Interfaces;
using NetCash.Dominio.Entidades;
using NetCash.Dominio.Enumeraciones;
using NetCash.Infraestructura.Persistencia;

namespace NetCash.Infraestructura.Repositorios;

public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly NetCashDbContext _context;

    public UsuarioRepositorio(
        NetCashDbContext context)
    {
        _context = context;
    }

    // ==========================================
    // CONSULTAR TODOS LOS USUARIOS
    // ==========================================

    public async Task<List<Usuario>>
        ObtenerTodosAsync()
    {
        return await _context.Usuarios
            .AsNoTracking()
            .Include(x => x.Rol)
            .OrderByDescending(x => x.Id)
            .ToListAsync();
    }

    // ==========================================
    // CONSULTAR USUARIO POR IDENTIFICADOR
    // ==========================================

    public async Task<Usuario?>
        ObtenerPorIdAsync(int id)
    {
        return await _context.Usuarios
            .Include(x => x.Rol)
            .FirstOrDefaultAsync(x => x.Id == id);
    }

    // ==========================================
    // CONSULTAR USUARIO RESPONSABLE
    // ==========================================

    public async Task<Usuario?>
        ObtenerResponsableAsync(int id)
    {
        return await _context.Usuarios
            .AsNoTracking()
            .Include(x => x.Rol)
            .FirstOrDefaultAsync(x =>
                x.Id == id &&
                x.Activo &&
                x.Estado == EstadoUsuario.Activo &&
                x.Rol.Activo);
    }

    // ==========================================
    // CONSULTAR ROL
    // ==========================================

    public async Task<Rol?>
        ObtenerRolPorIdAsync(int rolId)
    {
        return await _context.Roles
            .FirstOrDefaultAsync(x =>
                x.Id == rolId &&
                x.Activo);
    }

    // ==========================================
    // VERIFICAR NOMBRE DE USUARIO DUPLICADO
    // ==========================================

    public async Task<bool>
        ExisteNombreUsuarioAsync(
            string nombreUsuario)
    {
        var nombreNormalizado =
            nombreUsuario.Trim().ToLowerInvariant();

        return await _context.Usuarios
            .IgnoreQueryFilters()
            .AnyAsync(x =>
                x.NombreUsuario.ToLower() ==
                    nombreNormalizado);
    }

    // ==========================================
    // CONSULTAR USUARIOS PARA VALIDAR DUPLICADOS
    // ==========================================

    public async Task<List<Usuario>>
        ObtenerParaValidarDuplicadosAsync(
            int? excluirId = null)
    {
        var consulta = _context.Usuarios
            .IgnoreQueryFilters()
            .AsNoTracking()
            .AsQueryable();

        if (excluirId.HasValue)
        {
            consulta = consulta.Where(x =>
                x.Id != excluirId.Value);
        }

        return await consulta.ToListAsync();
    }

    // ==========================================
    // CONTAR ADMINISTRADORES ACTIVOS
    // ==========================================

    public async Task<int>
        ContarAdministradoresActivosAsync()
    {
        return await _context.Usuarios
            .CountAsync(x =>
                x.Activo &&
                x.Estado == EstadoUsuario.Activo &&
                x.Rol.Tipo == TipoRol.Administrador &&
                x.Rol.Activo);
    }

    // ==========================================
    // AGREGAR USUARIO
    // ==========================================

    public async Task AgregarAsync(
        Usuario usuario)
    {
        await _context.Usuarios.AddAsync(usuario);
    }

    // ==========================================
    // GUARDAR CAMBIOS
    // ==========================================

    public async Task GuardarCambiosAsync()
    {
        await _context.SaveChangesAsync();
    }
}