using System.ComponentModel.DataAnnotations;
using NetCash.Aplicacion.DTOs.Usuarios;
using NetCash.Aplicacion.Interfaces;
using NetCash.Dominio.Entidades;
using NetCash.Dominio.Enumeraciones;

namespace NetCash.Aplicacion.Servicios;

public class UsuarioServicio : IUsuarioServicio
{
    private readonly IUsuarioRepositorio _repositorio;
    private readonly ICifradoServicio _cifrado;
    private readonly IContrasenaServicio _contrasena;

    public UsuarioServicio(
        IUsuarioRepositorio repositorio,
        ICifradoServicio cifrado,
        IContrasenaServicio contrasena)
    {
        _repositorio = repositorio;
        _cifrado = cifrado;
        _contrasena = contrasena;
    }

    // ==========================================
    // CONSULTAR TODOS LOS USUARIOS
    // ==========================================

    public async Task<List<UsuarioDetalleRespuesta>>
        ObtenerTodosAsync()
    {
        var usuarios =
            await _repositorio.ObtenerTodosAsync();

        return usuarios.Select(Mapear).ToList();
    }

    // ==========================================
    // CONSULTAR USUARIO POR ID
    // ==========================================

    public async Task<UsuarioDetalleRespuesta?>
        ObtenerPorIdAsync(int id)
    {
        var usuario =
            await _repositorio.ObtenerPorIdAsync(id);

        return usuario is null
            ? null
            : Mapear(usuario);
    }

    // ==========================================
    // CREAR USUARIO
    // ==========================================

    public async Task<UsuarioDetalleRespuesta> CrearAsync(
        UsuarioSolicitud solicitud,
        int administradorId)
    {
        ValidarSolicitud(solicitud);

        var responsable =
            await ObtenerResponsableAsync(administradorId);

        var esAdministrador =
            responsable.Rol.Tipo == TipoRol.Administrador;

        var esGestor =
            responsable.Rol.Tipo == TipoRol.Gestor;

        if (!esAdministrador && !esGestor)
        {
            throw new UnauthorizedAccessException(
                "No tiene permisos para crear usuarios.");
        }

        var nombreUsuario = solicitud.NombreUsuario
            .Trim()
            .ToLowerInvariant();

        var existe =
            await _repositorio.ExisteNombreUsuarioAsync(
                nombreUsuario);

        if (existe)
        {
            throw new InvalidOperationException(
                "El nombre de usuario ya existe.");
        }

        var rol =
            await _repositorio.ObtenerRolPorIdAsync(
                solicitud.RolId);

        if (rol is null)
        {
            throw new InvalidOperationException(
                "El rol seleccionado no existe.");
        }

        if (rol.Tipo != TipoRol.Gestor &&
            rol.Tipo != TipoRol.Cajero)
        {
            throw new InvalidOperationException(
                "Solo se permite crear gestores y cajeros.");
        }

        await ValidarDuplicadosAsync(
            solicitud.Identificacion,
            solicitud.Correo);

        var ahora = DateTime.UtcNow;

        var usuario = new Usuario
        {
            NombreUsuario = nombreUsuario,

            Nombres = solicitud.Nombres.Trim(),

            Apellidos = solicitud.Apellidos.Trim(),

            IdentificacionCifrada = _cifrado.Cifrar(
                solicitud.Identificacion.Trim()),

            CorreoCifrado = _cifrado.Cifrar(
                solicitud.Correo.Trim().ToLowerInvariant()),

            RolId = rol.Id,

            Rol = rol,

            Estado = esAdministrador
                ? EstadoUsuario.Activo
                : EstadoUsuario.PendienteAprobacion,

            UsuarioCreacionId = responsable.Id,

            UsuarioAprobacionId = esAdministrador
                ? responsable.Id
                : null,

            FechaAprobacion = esAdministrador
                ? ahora
                : null,

            FechaCreacion = ahora,

            Activo = true,

            SesionActiva = false
        };

        usuario.ContrasenaHash =
            _contrasena.GenerarHash(
                usuario,
                solicitud.Contrasena);

        await _repositorio.AgregarAsync(usuario);

        await _repositorio.GuardarCambiosAsync();

        return Mapear(usuario);
    }

    // ==========================================
    // ACTUALIZAR USUARIO
    // ==========================================

    public async Task<UsuarioDetalleRespuesta?>
        ActualizarAsync(
            int id,
            UsuarioActualizarSolicitud solicitud,
            int administradorId)
    {
        await ValidarAdministradorAsync(administradorId);

        ValidarSolicitud(solicitud);

        var usuario =
            await _repositorio.ObtenerPorIdAsync(id);

        if (usuario is null)
        {
            return null;
        }

        if (id == administradorId &&
            usuario.RolId != solicitud.RolId)
        {
            throw new InvalidOperationException(
                "No puede modificar su propio rol.");
        }

        var rol =
            await _repositorio.ObtenerRolPorIdAsync(
                solicitud.RolId);

        if (rol is null)
        {
            throw new InvalidOperationException(
                "El rol seleccionado no existe.");
        }

        if (usuario.RolId != rol.Id &&
            rol.Tipo != TipoRol.Gestor &&
            rol.Tipo != TipoRol.Cajero)
        {
            throw new InvalidOperationException(
                "Solo se permite asignar los roles de gestor o cajero.");
        }

        if (usuario.Rol.Tipo == TipoRol.Administrador &&
            rol.Tipo != TipoRol.Administrador &&
            usuario.Estado == EstadoUsuario.Activo)
        {
            var totalAdministradores =
                await _repositorio
                    .ContarAdministradoresActivosAsync();

            if (totalAdministradores <= 1)
            {
                throw new InvalidOperationException(
                    "Debe existir al menos un administrador activo.");
            }
        }

        await ValidarDuplicadosAsync(
            solicitud.Identificacion,
            solicitud.Correo,
            id);

        usuario.Nombres =
            solicitud.Nombres.Trim();

        usuario.Apellidos =
            solicitud.Apellidos.Trim();

        usuario.IdentificacionCifrada =
            _cifrado.Cifrar(
                solicitud.Identificacion.Trim());

        usuario.CorreoCifrado =
            _cifrado.Cifrar(
                solicitud.Correo.Trim().ToLowerInvariant());

        if (usuario.RolId != rol.Id)
        {
            usuario.SesionActiva = false;
        }

        usuario.RolId = rol.Id;

        usuario.Rol = rol;

        usuario.FechaActualizacion = DateTime.UtcNow;

        await _repositorio.GuardarCambiosAsync();

        return Mapear(usuario);
    }

    // ==========================================
    // APROBAR USUARIO
    // ==========================================

    public async Task<bool> AprobarAsync(
        int id,
        int administradorId)
    {
        await ValidarAdministradorAsync(administradorId);

        var usuario =
            await _repositorio.ObtenerPorIdAsync(id);

        if (usuario is null)
        {
            return false;
        }

        if (usuario.Estado !=
            EstadoUsuario.PendienteAprobacion)
        {
            throw new InvalidOperationException(
                "El usuario no está pendiente de aprobación.");
        }

        if (!usuario.Rol.Activo ||
            (usuario.Rol.Tipo != TipoRol.Gestor &&
             usuario.Rol.Tipo != TipoRol.Cajero))
        {
            throw new InvalidOperationException(
                "El usuario no tiene un rol válido para aprobación.");
        }

        usuario.Estado = EstadoUsuario.Activo;

        usuario.Activo = true;

        usuario.UsuarioAprobacionId = administradorId;

        usuario.FechaAprobacion = DateTime.UtcNow;

        usuario.FechaActualizacion = DateTime.UtcNow;

        await _repositorio.GuardarCambiosAsync();

        return true;
    }

    // ==========================================
    // ACTUALIZAR ESTADO DEL USUARIO
    // ==========================================

    public async Task<UsuarioDetalleRespuesta?>
        ActualizarEstadoAsync(
            int id,
            UsuarioEstadoSolicitud solicitud,
            int administradorId)
    {
        await ValidarAdministradorAsync(administradorId);

        ValidarSolicitud(solicitud);

        var usuario =
            await _repositorio.ObtenerPorIdAsync(id);

        if (usuario is null)
        {
            return null;
        }

        var nuevoEstado =
            (EstadoUsuario)solicitud.Estado;

        // Validar los estados permitidos.

        if (nuevoEstado != EstadoUsuario.Activo &&
            nuevoEstado != EstadoUsuario.Inactivo &&
            nuevoEstado != EstadoUsuario.Bloqueado)
        {
            throw new ValidationException(
                "El estado seleccionado no es válido.");
        }

        // Proteger la cuenta del administrador actual.

        if (id == administradorId &&
            nuevoEstado != EstadoUsuario.Activo)
        {
            throw new InvalidOperationException(
                "No puede bloquear ni desactivar su propia cuenta.");
        }

        // Impedir que se omita la aprobación.

        if (usuario.Estado ==
            EstadoUsuario.PendienteAprobacion)
        {
            throw new InvalidOperationException(
                "El usuario debe pasar primero por el proceso de aprobación.");
        }

        // Verificar que el rol este habilitado.

        if (nuevoEstado == EstadoUsuario.Activo &&
            !usuario.Rol.Activo)
        {
            throw new InvalidOperationException(
                "No se puede activar un usuario con un rol inactivo.");
        }

        // Evitar modificaciones innecesarias.

        if (usuario.Estado == nuevoEstado)
        {
            return Mapear(usuario);
        }

        // Proteger al ultimo administrador activo.

        if (usuario.Rol.Tipo == TipoRol.Administrador &&
            usuario.Estado == EstadoUsuario.Activo &&
            nuevoEstado != EstadoUsuario.Activo)
        {
            var totalAdministradores =
                await _repositorio
                    .ContarAdministradoresActivosAsync();

            if (totalAdministradores <= 1)
            {
                throw new InvalidOperationException(
                    "Debe existir al menos un administrador activo.");
            }
        }

        // Actualizar el estado.

        usuario.Estado = nuevoEstado;

        usuario.FechaActualizacion = DateTime.UtcNow;

        // Marcar la sesion como inactiva.

        if (nuevoEstado != EstadoUsuario.Activo)
        {
            usuario.SesionActiva = false;
        }

        // Guardar los cambios.

        await _repositorio.GuardarCambiosAsync();

        return Mapear(usuario);
    }

    // ==========================================
    // ELIMINAR USUARIO LOGICAMENTE
    // ==========================================

    public async Task<bool> EliminarAsync(
        int id,
        int administradorId)
    {
        await ValidarAdministradorAsync(administradorId);

        if (id == administradorId)
        {
            throw new InvalidOperationException(
                "No puede eliminar su propia cuenta.");
        }

        var usuario =
            await _repositorio.ObtenerPorIdAsync(id);

        if (usuario is null)
        {
            return false;
        }

        if (usuario.Rol.Tipo == TipoRol.Administrador &&
            usuario.Estado == EstadoUsuario.Activo)
        {
            var totalAdministradores =
                await _repositorio
                    .ContarAdministradoresActivosAsync();

            if (totalAdministradores <= 1)
            {
                throw new InvalidOperationException(
                    "Debe existir al menos un administrador activo.");
            }
        }

        usuario.Estado = EstadoUsuario.Inactivo;

        usuario.SesionActiva = false;

        usuario.Eliminar();

        await _repositorio.GuardarCambiosAsync();

        return true;
    }

    // ==========================================
    // VALIDAR RESPONSABLE DE LA OPERACION
    // ==========================================

    private async Task<Usuario> ObtenerResponsableAsync(
        int responsableId)
    {
        var responsable =
            await _repositorio.ObtenerResponsableAsync(
                responsableId);

        if (responsable is null)
        {
            throw new UnauthorizedAccessException(
                "El usuario responsable no está autorizado.");
        }

        return responsable;
    }

    // ==========================================
    // VALIDAR PERMISOS ADMINISTRATIVOS
    // ==========================================

    private async Task ValidarAdministradorAsync(
        int administradorId)
    {
        var administrador =
            await ObtenerResponsableAsync(
                administradorId);

        if (administrador.Rol.Tipo !=
            TipoRol.Administrador)
        {
            throw new UnauthorizedAccessException(
                "Esta operación requiere permisos de administrador.");
        }
    }

    // ==========================================
    // VALIDAR DTO
    // ==========================================

    private static void ValidarSolicitud(object solicitud)
    {
        ArgumentNullException.ThrowIfNull(solicitud);

        Validator.ValidateObject(
            solicitud,
            new ValidationContext(solicitud),
            validateAllProperties: true);
    }

    // ==========================================
    // VALIDAR IDENTIFICACION Y CORREO DUPLICADOS
    // ==========================================

    private async Task ValidarDuplicadosAsync(
        string identificacion,
        string correo,
        int? excluirId = null)
    {
        var usuarios =
            await _repositorio
                .ObtenerParaValidarDuplicadosAsync(
                    excluirId);

        foreach (var usuario in usuarios)
        {
            var identificacionActual =
                _cifrado.Descifrar(
                    usuario.IdentificacionCifrada);

            var correoActual =
                _cifrado.Descifrar(
                    usuario.CorreoCifrado);

            if (identificacionActual ==
                identificacion.Trim())
            {
                throw new InvalidOperationException(
                    "La identificación ya está registrada.");
            }

            if (string.Equals(
                correoActual,
                correo.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "El correo ya está registrado.");
            }
        }
    }

    // ==========================================
    // MAPEAR ENTIDAD A DTO
    // ==========================================

    private UsuarioDetalleRespuesta Mapear(
        Usuario usuario)
    {
        return new UsuarioDetalleRespuesta
        {
            Id = usuario.Id,

            NombreUsuario = usuario.NombreUsuario,

            Nombres = usuario.Nombres,

            Apellidos = usuario.Apellidos,

            Identificacion = _cifrado.Descifrar(
                usuario.IdentificacionCifrada),

            Correo = _cifrado.Descifrar(
                usuario.CorreoCifrado),

            RolId = usuario.RolId,

            Rol = usuario.Rol.Nombre,

            Estado = usuario.Estado.ToString(),

            Activo = usuario.Activo,

            FechaCreacion = usuario.FechaCreacion,

            FechaAprobacion = usuario.FechaAprobacion
        };
    }
}