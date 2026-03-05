using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Helpers;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Extensions.Configuration;

namespace LaPatrona.API.Controllers
{
    [Route("api/usuario")]
    [ApiController]
    public class UsuarioController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public UsuarioController(IUsuarioRepository usuarioRepository, ConfigContext context, IConfiguration configuration)
        {
            _usuarioRepository = usuarioRepository;
            _context = context;
            _configuration = configuration;
        }


        
        [HttpGet("activos")]
        public async Task<IActionResult> GetUsuariosActivos([FromQuery] string pSearch = "")
        {
            var usuarios = await _usuarioRepository.getList(pSearch);
            return Ok(usuarios);
        }

          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        [HttpGet("lista")]
        public async Task<IActionResult> GetAllUsuarios([FromQuery] string pSearch = "")
        {
            var usuarios = await _usuarioRepository.getAllList(pSearch);
            return Ok(usuarios);
        }

        [HttpGet("por-rol-activos/{idRol:int}")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetUsuariosPorRolActivos(int idRol)
        {
            var usuarios = await _usuarioRepository.getUsuariosPorRolActivos(idRol);
            return Ok(usuarios);
        }

        // Obtener usuario por ID
        [HttpGet("{pId:int}")]
         [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetUsuarioPorId(int pId)
        {
            var usuario = await _usuarioRepository.getById(pId);
            if (usuario == null)
            {
                return NotFound("Usuario no encontrado.");
            }
            return Ok(usuario);
        }

        // Guardar un nuevo usuario
        [HttpPost("guardar")]
        public async Task<IActionResult> GuardarUsuario([FromBody] UsuarioDTO usuario)
        {
            if (usuario == null)
            {
                return BadRequest("El usuario no puede ser nulo.");
            }

            // Validar que el IdRol exista en la tabla Rol
            var rolExistente = await _context.ROL.FirstOrDefaultAsync(r => r.IdRol == usuario.IdRol);
            if (rolExistente == null)
            {
                return BadRequest("El Rol especificado no existe.");
            }

            // Encriptar la contraseña antes de guardar
            string passwordEncriptado = PasswordHelper.EncryptPassword(usuario.Password);

            var nuevoUsuario = new Usuario
            {
                Estado = true,
                Codigo = usuario.Codigo,
                Password = passwordEncriptado,
                Nombre = usuario.Nombre,
                Apellido = usuario.Apellido,
                IdRol = usuario.IdRol,
                IdDia = usuario.IdDia,
                TipoDoc = usuario.TipoDoc,
                Documento = usuario.Documento,
                Correo = usuario.Correo,
                Telefono = usuario.Telefono,
                FechaIngreso = DateTime.Now,
                FechaEliminado = null,
                Sueldo = usuario.Sueldo
            };

            _context.USUARIO.Add(nuevoUsuario);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Usuario guardado correctamente." });
        }

        // Actualizar un usuario existente
        [HttpPut("actualizar")]
  [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> ActualizarUsuario([FromBody] UsuarioDTO usuario)
        {
            if (usuario == null)
            {
                return BadRequest("El usuario no puede ser nulo.");
            }

            var rolExistente = await _context.ROL.FirstOrDefaultAsync(r => r.IdRol == usuario.IdRol);
            if (rolExistente == null)
            {
                return BadRequest("El Rol especificado no existe.");
            }

            var usuarioExistente = await _context.USUARIO.FirstOrDefaultAsync(u => u.IdUsuario == usuario.IDUsuario);
            if (usuarioExistente == null)
            {
                return NotFound("Usuario no encontrado.");
            }

            try
            {
                usuarioExistente.Nombre = usuario.Nombre;
                usuarioExistente.Apellido = usuario.Apellido;
                usuarioExistente.Codigo = usuario.Codigo;

                // Solo actualizar password si se proporcionó uno nuevo
                if (!string.IsNullOrEmpty(usuario.Password))
                {
                    usuarioExistente.Password = PasswordHelper.EncryptPassword(usuario.Password);
                }

                usuarioExistente.TipoDoc = usuario.TipoDoc;
                usuarioExistente.Documento = usuario.Documento;
                usuarioExistente.Correo = usuario.Correo;
                usuarioExistente.Telefono = usuario.Telefono;
                usuarioExistente.IdRol = usuario.IdRol;
                usuarioExistente.IdDia = usuario.IdDia;
                usuarioExistente.Sueldo = usuario.Sueldo;

                if (usuario.FechaEliminado.HasValue && usuario.FechaEliminado.Value.Year >= 1753)
                {
                    usuarioExistente.FechaEliminado = usuario.FechaEliminado;
                }
                else
                {
                    usuarioExistente.FechaEliminado = null;
                }

                await _context.SaveChangesAsync();
                return Ok(new { success = true, message = "Usuario actualizado correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error al actualizar el usuario.", error = ex.Message });
            }
        }

[HttpPut("actualizar-dia-descanso/{idUsuario}")]
  [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
public async Task<IActionResult> ActualizarDiaDescanso(int idUsuario, [FromBody] DiaDescansoDTO model)
{
    try
    {
        var usuario = await _context.USUARIO.FindAsync(idUsuario);
        if (usuario == null)
        {
            return NotFound(new { success = false, message = "Usuario no encontrado." });
        }

        // 1. Guardamos el día de descanso (Lunes, Martes...)
        usuario.IdDia = model.IdDia;

        // 2. IMPORTANTE: YA NO CAMBIAMOS EL ESTADO
        // Siempre lo dejamos en 'true' (Activo) para que no desaparezca de las listas,
        // ni se bloquee los otros días de la semana.
        usuario.Estado = true; 

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Día de descanso asignado correctamente." });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { success = false, message = "Error interno.", error = ex.Message });
    }
}

        [HttpGet("listaDias")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetDias()
        {
            var dias = await _context.DIA.ToListAsync();
            return Ok(dias);
        }

        [HttpPut("actualizar-area/{idUsuario}")]
     [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> ActualizarArea(int idUsuario, [FromBody] int? idArea)
        {
            try
            {
                var usuario = await _context.USUARIO.FindAsync(idUsuario);
                if (usuario == null)
                {
                    return NotFound(new { success = false, message = "Usuario no encontrado." });
                }

                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Área actualizada correctamente." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Error al actualizar el área.", error = ex.Message });
            }
        }

        [HttpDelete("eliminar/{id}")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> EliminarUsuario(int id)
        {

            var idUsuarioAccion = User.FindFirst("idUsuario")?.Value;
            if (string.IsNullOrEmpty(idUsuarioAccion)) return Unauthorized();
            int idUsuarioInt = int.Parse(idUsuarioAccion);

            string ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP_DESCONOCIDA";

            var result = await _usuarioRepository.deleteItem(id, idUsuarioInt,  ipOrigen );
            if (!result.success)
            {
                return NotFound(result.message);
            }
            return Ok(new { success = true, message = "Usuario desactivado correctamente." });
        }

        [HttpGet("inactivos")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetUsuariosInactivos([FromQuery] string pSearch = "")
        {
            var usuarios = await _usuarioRepository.getInactivosList(pSearch);
            return Ok(usuarios);
        }

        [HttpPut("recuperar/{id}")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> RecuperarUsuario(int id)
        {
            var result = await _usuarioRepository.RecuperarUsuario(id);
            if (!result.success)
            {
                return NotFound(result.message);
            }
            return Ok(new { success = true, message = "Usuario recuperado correctamente." });
        }


       /*
        [HttpGet("por-area-activos/{idArea:int}")]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> GetUsuariosPorAreaActivos(int idArea)
        {
            var usuarios = await _usuarioRepository.getUsuariosPorAreaActivos(idArea);
            return Ok(usuarios);
        }
        */

        [HttpGet("por-dia-activos/{idDia:int}")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetUsuariosPorDiaActivos(int idDia)
        {
            var usuarios = await _usuarioRepository.getUsuariosPorDiaActivos(idDia);
            return Ok(usuarios);
        }

       [HttpPost("login")]
public async Task<IActionResult> Login([FromBody] LoginRequestDTO request)
{
    // 1. Validar usuario y contraseña
    var usuario = await _usuarioRepository.ValidarLogin(request.Codigo, request.Password);
    
    if (usuario == null)
        return Unauthorized(new { success = false, message = "Credenciales inválidas" });

    if (usuario.IdDia.HasValue) 
    {
        try 
        {
            // A. Buscamos el nombre del día en la base de datos usando el ID
            var diaDescansoDb = await _context.DIA.FindAsync(usuario.IdDia.Value);

            if (diaDescansoDb != null)
            {
                // B. Obtenemos el nombre del día de HOY en español (ej: "lunes", "martes")
                var culturaEsp = new System.Globalization.CultureInfo("es-ES");
                string nombreDiaHoy = culturaEsp.DateTimeFormat.GetDayName(DateTime.Now.DayOfWeek);

                // C. Comparamos (Ignorando mayúsculas, minúsculas y tildes si es posible)
                // Esto asegura que "Lunes" sea igual a "lunes"
                if (string.Equals(nombreDiaHoy, diaDescansoDb.Nombre, StringComparison.CurrentCultureIgnoreCase))
                {
                    return Unauthorized(new { 
                        success = false, 
                        message = $"Hoy es {nombreDiaHoy}, tu día de descanso. No puedes iniciar sesión." 
                    });
                }
            }
        }
        catch (Exception ex)
        {
            // Si algo falla en la verificación del día, permitimos entrar o logueamos el error
            // (Opcional: puedes retornar error 500 si prefieres ser estricto)
            Console.WriteLine("Error verificando día de descanso: " + ex.Message);
        }
    }
    // =========================================================================

    // 3. Generación del Token (Código original)
    var tokenHandler = new JwtSecurityTokenHandler();
    var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"]);

    var tokenDescriptor = new SecurityTokenDescriptor
    {
        Subject = new ClaimsIdentity(new Claim[]
        {
            new Claim(ClaimTypes.Name, usuario.Codigo),
            new Claim("idUsuario", usuario.IDUsuario.ToString()),
            new Claim(ClaimTypes.Role, usuario.Rol.ToUpperInvariant()),
            new Claim("idRol", usuario.IdRol.ToString()),
            new Claim("TokenVersion", usuario.TokenVersion.ToString())
        }),
        Expires = DateTime.UtcNow.AddMinutes(Convert.ToDouble(_configuration["Jwt:ExpireMinutes"])),
        SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
        Issuer = _configuration["Jwt:Issuer"],
        Audience = _configuration["Jwt:Audience"]
    };

    var token = tokenHandler.CreateToken(tokenDescriptor);
    var tokenString = tokenHandler.WriteToken(token);

    return Ok(new
    {
        success = true,
        token = tokenString,
        usuario = new
        {
            usuario.IDUsuario,
            usuario.Nombre,
            usuario.Apellido,
            usuario.Rol,
            usuario.IdRol
        }
    });
}

        
     
        [HttpPost("actualizar-password")]
        [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> ActualizarPassword([FromBody] ActualizarPasswordDTO model)
        {
            var usuario = await _context.USUARIO.FirstOrDefaultAsync(u => u.Codigo == model.Codigo);
            if (usuario == null)
                return NotFound("Usuario no encontrado");

            usuario.Password = PasswordHelper.EncryptPassword(model.NuevaPassword);
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Contraseña actualizada" });
        }

        public class ActualizarPasswordDTO
        {
            public string Codigo { get; set; }
            public string NuevaPassword { get; set; }
        }

        // En UsuarioController.cs

[HttpGet("por-rol-todos/{idRol:int}")]
  [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
public async Task<IActionResult> GetUsuariosPorRolTodos(int idRol)
{
    // Buscamos usuarios por rol que NO estén eliminados (FechaEliminado == null)
    // PERO que pueden estar Activos (true) o Inactivos (false)
    var usuarios = await _context.USUARIO
        .Where(u => u.IdRol == idRol && u.FechaEliminado == null)
        .ToListAsync();

    return Ok(usuarios);
}
    }

    
}