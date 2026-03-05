using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PropinasController : ControllerBase
    {
        private readonly IPropinasRepository _propinaRepository;

        public PropinasController(IPropinasRepository propinaRepository)
        {
            _propinaRepository = propinaRepository;
        }

        // GET: api/Propinas
        [HttpGet]
        [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetAll([FromQuery] string search = "")
        {
            var propinas = await _propinaRepository.getAllList(search);
            return Ok(propinas);
        }

        // GET: api/Propinas/5
        [HttpGet("{id}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> GetById(int id)
        {
            var propina = await _propinaRepository.getById(id);

            if (propina == null)
            {
                return NotFound("Propina no encontrada");
            }

            return Ok(propina);
        }

        // NUEVO ENDPOINT: Obtener propina por ID de pedido
        // GET: api/Propinas/pedido/5
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        [HttpGet("pedido/{idPedido}")]
        public async Task<IActionResult> GetPropinaPorPedido(int idPedido)
        {
            var propina = await _propinaRepository.GetPropinaPorPedido(idPedido);

            if (propina == null)
            {
                // Si no se encuentra la propina, retornar un objeto con monto 0
                // en lugar de NotFound para facilitar el manejo en el frontend
                return Ok(new PropinasDTO 
                { 
                    IDPropina = 0,
                    MontoPropina = 0,
                    FechaPropina = DateTime.MinValue,
                    IDUsuario = 0,
                    Usuario = "",
                    IDPedido = idPedido
                });
            }

            return Ok(propina);
        }

    // GET: api/Propinas/total-por-usuario/5
[HttpGet("total-por-usuario/{usuarioId}")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Caja},{Roles.Mesero}")]
public async Task<IActionResult> GetTotalPropinasPorUsuario(int usuarioId)
{
    try
    {
        var total = await _propinaRepository.GetTotalPropinasPorUsuario(usuarioId);
        return Ok(total);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en GetTotalPropinasPorUsuario: {ex}");
        return BadRequest(0m);
    }
}
        // POST: api/Propinas
        [HttpPost]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> Create([FromBody] PropinasDTO propinaDTO)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _propinaRepository.saveItem(propinaDTO);

            if (!result.success)
            {
                return BadRequest(result.message);
            }

            return CreatedAtAction(nameof(GetById), new { id = propinaDTO.IDPropina }, propinaDTO);
        }

        // PUT: api/Propinas/5
        [HttpPut("{id}")]
        [Authorize(Roles = $"{Roles.Administrador}")]
        public async Task<IActionResult> Update(int id, [FromBody] PropinasDTO propinaDTO)
        {
            if (id != propinaDTO.IDPropina)
            {
                return BadRequest("ID de propina no coincide");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _propinaRepository.updateItem(propinaDTO);

            if (!result.success)
            {
                return BadRequest(result.message);
            }

            return NoContent();
        }


[HttpGet("total-caja-actual")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> GetTotalPropinasCajaActual()
        {
            try
            {
                var total = await _propinaRepository.GetTotalPropinasDuranteCajaActual();
                
                return Ok(new 
                {
                    success = true,
                    totalPropinas = total,
                    mensaje = $"Total de propinas durante caja actual: S/ {total:F2}"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTotalPropinasCajaActual: {ex}");
                return BadRequest(new 
                {
                    success = false,
                    message = $"Error al obtener total de propinas: {ex.Message}"
                });
            }
        }

        // NUEVO ENDPOINT: Obtener lista de propinas durante caja actual (opcional)
        // GET: api/Propinas/caja-actual
        [HttpGet("caja-actual")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> GetPropinasCajaActual()
        {
            try
            {
                var propinas = await _propinaRepository.GetPropinasDuranteCajaActual();
                
                // Calcular total
                var total = propinas.Sum(p => p.MontoPropina);
                
                return Ok(new 
                {
                    success = true,
                    totalPropinas = total,
                    cantidad = propinas.Count,
                    propinas = propinas
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPropinasCajaActual: {ex}");
                return BadRequest(new 
                {
                    success = false,
                    message = $"Error al obtener propinas de caja actual: {ex.Message}"
                });
            }
        }

[HttpDelete("all")]
[Authorize(Roles = $"{Roles.Administrador}")]
        public async Task<IActionResult> DeleteAll()
        {
            var result = await _propinaRepository.deleteAll();

            if (!result.success)
            {
                return BadRequest(result.message);
            }

            return Ok(new { message = result.message });
        }
        // DELETE: api/Propinas/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _propinaRepository.deleteItem(id);

            if (!result.success)
            {
                return BadRequest(result.message);
            }

            return NoContent();
        }
    }
}