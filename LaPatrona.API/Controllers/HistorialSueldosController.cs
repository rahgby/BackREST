using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class HistorialSueldosController : ControllerBase
    {
        private readonly IHistorialSueldosRepository _historialSueldosRepository;
        private readonly IUsuarioRepository _usuarioRepository; // Necesitarás inyectar esto
        private readonly IPropinasRepository _propinasRepository; // Necesitarás inyectar esto

        public HistorialSueldosController(
            IHistorialSueldosRepository historialSueldosRepository,
            IUsuarioRepository usuarioRepository,
            IPropinasRepository propinasRepository)
        {
            _historialSueldosRepository = historialSueldosRepository;
            _usuarioRepository = usuarioRepository;
            _propinasRepository = propinasRepository;
        }

        [HttpGet]
      [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetAll([FromQuery] string search = "")
        {
            var result = await _historialSueldosRepository.getList(search);
            return Ok(result);
        }

        [HttpGet("{id}")]
        [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> GetById(int id)
        {
            var result = await _historialSueldosRepository.getById(id);
            
            if (result == null)
            {
                return NotFound(new { message = "Registro no encontrado" });
            }

            return Ok(result);
        }

        [HttpPost]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> Create([FromBody] HistorialSueldosDTO historialSueldosDTO)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _historialSueldosRepository.saveItem(historialSueldosDTO);

            if (!result.success)
            {
                return BadRequest(result);
            }

            return CreatedAtAction(nameof(GetById), new { id = historialSueldosDTO.IdHistorial }, historialSueldosDTO);
        }

        
        
        [HttpPut("actualizar")]
        [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

public async Task<IActionResult> ActualizarHistorial([FromBody] HistorialSueldosDTO historialDTO)
{
    if (historialDTO == null)
    {
        return BadRequest("El historial no puede ser nulo.");
    }

    // Usar el repositorio en lugar de _context directamente
    var result = await _historialSueldosRepository.updateItem(historialDTO);

    if (!result.success)
    {
        return BadRequest(result.message);
    }

    return Ok(result);
}



        [HttpDelete("{id}")]
       [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> Delete(int id)
        {
            var result = await _historialSueldosRepository.deleteItem(id);

            if (!result.success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

     [HttpGet("generar-sueldos-hoy")]
       [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

public async Task<IActionResult> GenerarSueldosHoy()
{
    try
    {
        var usuarios = await _usuarioRepository.getList();
        var fechaHoy = DateTime.Today;
        var resultados = new List<ResponseCommonDTO>();

        foreach (var usuario in usuarios)
        {
            var historialHoy = await _historialSueldosRepository.getList();
            var existe = historialHoy.Any(h => h.IdUsuario == usuario.IDUsuario && 
                                             h.FechaCalculo.Date == fechaHoy);

            if (!existe)
            {
                var totalPropinas = await _propinasRepository.GetTotalPropinasPorUsuarioHoy(usuario.IDUsuario);
                var sueldoBase = usuario.Sueldo ?? 0m; // Solo aquí usamos ?? porque usuario.Sueldo es decimal?

                var nuevoRegistro = new HistorialSueldosDTO
                {
                    IdUsuario = usuario.IDUsuario,
                    TotalPropinas = totalPropinas,
                    Bonos = 0m,
                    Descuentos = 0m,
                    Sueldo = sueldoBase,
                    SueldoNeto = sueldoBase + totalPropinas,
                    FechaCalculo = DateTime.Now,
                    Usuario = $"{usuario.Nombre} {usuario.Apellido}"
                };

                var result = await _historialSueldosRepository.saveItem(nuevoRegistro);
                
                resultados.Add(new ResponseCommonDTO 
                { 
                    success = result.success, 
                    message = result.success ? 
                        $"Sueldo generado para {usuario.Nombre}" : 
                        $"Error al generar sueldo para {usuario.Nombre}: {result.message}" 
                });
            }
            else
            {
                resultados.Add(new ResponseCommonDTO 
                { 
                    success = false, 
                    message = $"{usuario.Nombre} ya tiene registro hoy" 
                });
            }
        }

        return Ok(resultados);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new ResponseCommonDTO 
        { 
            success = false, 
            message = $"Error interno: {ex.Message}" 
        });
    }
}











[HttpGet("por-usuario/{usuarioId}")]
public async Task<IActionResult> GetByUsuarioId(int usuarioId)
{
    try
    {
        // Verificar si el usuario existe
        var usuario = await _usuarioRepository.getById(usuarioId);
        if (usuario == null)
        {
            return NotFound(new { message = "Usuario no encontrado" });
        }

        // Obtener el historial con el total de propinas
        var historial = await _historialSueldosRepository.GetByUsuarioId(usuarioId);
        
        if (historial == null)
        {
            return Ok(new 
            {
                Usuario = $"{usuario.Nombre} {usuario.Apellido}",
                Sueldo = usuario.Sueldo ?? 0,
                TotalPropinas = 0m,
                Bonos = 0m,
                Descuentos = 0m,
                SueldoNeto = usuario.Sueldo ?? 0,
                Mensaje = "El usuario no tiene registros de historial de sueldos"
            });
        }

        return Ok(historial);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = $"Error interno: {ex.Message}" });
    }
}
    }
}