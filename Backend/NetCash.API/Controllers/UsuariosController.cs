using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetCash.Aplicacion.DTOs.Usuarios;
using NetCash.Aplicacion.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace NetCash.API.Controllers;

[ApiController]
[Route("api/usuarios")]
[Authorize(Roles = "Administrador,Gestor")]
public class UsuariosController : ControllerBase
{
    private readonly IUsuarioServicio _servicio;
    private readonly ILogger<UsuariosController> _logger;

    public UsuariosController(
        IUsuarioServicio servicio,
        ILogger<UsuariosController> logger)
    {
        _servicio = servicio;
        _logger = logger;
    }

    // ==========================================
    // IDENTIFICAR USUARIO AUTENTICADO
    // ==========================================

    private bool ObtenerResponsableId(
        out int responsableId)
    {
        return int.TryParse(
            User.FindFirstValue(
                ClaimTypes.NameIdentifier),
            out responsableId)
            && responsableId > 0;
    }

    // ==========================================
    // CONSULTAR TODOS LOS USUARIOS
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpGet]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ObtenerTodos()
    {
        var usuarios =
            await _servicio.ObtenerTodosAsync();

        return Ok(usuarios);
    }

    // ==========================================
    // CONSULTAR USUARIO POR ID
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpGet("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ObtenerPorId(
        int id)
    {
        var usuario =
            await _servicio.ObtenerPorIdAsync(id);

        if (usuario is null)
        {
            return NotFound(new
            {
                mensaje = "Usuario no encontrado."
            });
        }

        return Ok(usuario);
    }

    // ==========================================
    // CREAR USUARIOS
    // ADMINISTRADOR Y GESTOR
    // ==========================================

    [HttpPost]
    [Authorize(Roles = "Administrador,Gestor")]
    public async Task<IActionResult> Crear(
        [FromBody] UsuarioSolicitud solicitud)
    {
        if (!ObtenerResponsableId(
            out var responsableId))
        {
            return Unauthorized(new
            {
                mensaje =
                    "No se pudo identificar al usuario."
            });
        }

        try
        {
            var usuario =
                await _servicio.CrearAsync(
                    solicitud,
                    responsableId);

            _logger.LogInformation(
                "Usuario creado. Id: {UsuarioId}. " +
                "Responsable: {ResponsableId}. " +
                "Estado: {Estado}",
                usuario.Id,
                responsableId,
                usuario.Estado);

            var mensaje =
                usuario.Estado == "PendienteAprobacion"
                    ? "Usuario registrado correctamente. " +
                      "Pendiente de aprobación administrativa."
                    : "Usuario creado correctamente.";

            return StatusCode(
                StatusCodes.Status201Created,
                new
                {
                    usuario.Id,
                    usuario.NombreUsuario,
                    usuario.Nombres,
                    usuario.Apellidos,
                    usuario.Identificacion,
                    usuario.Correo,
                    usuario.RolId,
                    usuario.Rol,
                    usuario.Estado,
                    usuario.Activo,
                    usuario.FechaCreacion,
                    usuario.FechaAprobacion,
                    mensaje
                });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                mensaje = ex.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                mensaje = ex.Message
            });
        }
    }

    // ==========================================
    // ACTUALIZAR USUARIO
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Actualizar(
        int id,
        [FromBody] UsuarioActualizarSolicitud solicitud)
    {
        if (!ObtenerResponsableId(
            out var responsableId))
        {
            return Unauthorized();
        }

        try
        {
            var usuario =
                await _servicio.ActualizarAsync(
                    id,
                    solicitud,
                    responsableId);

            if (usuario is null)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            _logger.LogInformation(
                "Usuario actualizado. Id: {UsuarioId}. " +
                "Administrador: {AdministradorId}",
                id,
                responsableId);

            return Ok(usuario);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                mensaje = ex.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                mensaje = ex.Message
            });
        }
    }

    // ==========================================
    // APROBAR USUARIO
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpPatch("{id:int}/aprobar")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Aprobar(
        int id)
    {
        if (!ObtenerResponsableId(
            out var responsableId))
        {
            return Unauthorized();
        }

        try
        {
            var aprobado =
                await _servicio.AprobarAsync(
                    id,
                    responsableId);

            if (!aprobado)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            _logger.LogInformation(
                "Usuario aprobado. Id: {UsuarioId}. " +
                "Administrador: {AdministradorId}",
                id,
                responsableId);

            return Ok(new
            {
                mensaje =
                    "Usuario aprobado correctamente."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                mensaje = ex.Message
            });
        }
    }

    // ==========================================
    // ACTUALIZAR ESTADO DEL USUARIO
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpPatch("{id:int}/estado")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ActualizarEstado(
        int id,
        [FromBody] UsuarioEstadoSolicitud solicitud)
    {
        if (!ObtenerResponsableId(
            out var responsableId))
        {
            return Unauthorized();
        }

        try
        {
            var usuario =
                await _servicio.ActualizarEstadoAsync(
                    id,
                    solicitud,
                    responsableId);

            if (usuario is null)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            _logger.LogInformation(
                "Estado de usuario actualizado. " +
                "Usuario: {UsuarioId}. " +
                "Estado: {Estado}. " +
                "Administrador: {AdministradorId}",
                id,
                usuario.Estado,
                responsableId);

            return Ok(usuario);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new
            {
                mensaje = ex.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                mensaje = ex.Message
            });
        }
    }

    // ==========================================
    // ELIMINAR USUARIO LOGICAMENTE
    // SOLO ADMINISTRADOR
    // ==========================================

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Eliminar(
        int id)
    {
        if (!ObtenerResponsableId(
            out var responsableId))
        {
            return Unauthorized();
        }

        try
        {
            var eliminado =
                await _servicio.EliminarAsync(
                    id,
                    responsableId);

            if (!eliminado)
            {
                return NotFound(new
                {
                    mensaje = "Usuario no encontrado."
                });
            }

            _logger.LogInformation(
                "Usuario eliminado logicamente. " +
                "Id: {UsuarioId}. " +
                "Administrador: {AdministradorId}",
                id,
                responsableId);

            return Ok(new
            {
                mensaje =
                    "Usuario eliminado correctamente."
            });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new
            {
                mensaje = ex.Message
            });
        }
    }
}