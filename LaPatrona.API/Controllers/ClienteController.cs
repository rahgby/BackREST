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

namespace LaPatrona.API.Controllers
{
    [Route("api/cliente")]
    [ApiController]
    public class ClienteController : ControllerBase
    {
        private readonly IClienteRepository _clienteRepository;
        private readonly ConfigContext _context;

        public ClienteController(IClienteRepository clienteRepository, ConfigContext context)
        {
            _clienteRepository = clienteRepository;
            _context = context;
        }

        // Obtener clientes activos
        [Route("activos")]
        [Authorize]

        [HttpGet]
        public async Task<IActionResult> GetClientesActivos(string pSearch = "")
        {
            var clientes = await _clienteRepository.getList(pSearch);
            return Ok(clientes);
        }

        // Obtener todos los clientes (activos e inactivos)
        [Route("lista")]
        [Authorize]

        [HttpGet]
        public async Task<IActionResult> GetAllClientes(string pSearch = "")
        {
            var clientes = await _clienteRepository.getAllList(pSearch);
            return Ok(clientes);
        }

        // Obtener cliente por ID
        [Route("{pId:int}")]
        [HttpGet]
        [Authorize(Roles = Roles.Administrador)]

        public async Task<IActionResult> GetClientePorId(int pId)
        {
            var cliente = await _clienteRepository.getById(pId);
            if (cliente == null)
            {
                return NotFound("Cliente no encontrado.");
            }
            return Ok(cliente);
        }

       // Guardar un nuevo cliente
[HttpPost("guardar")]
  [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

public async Task<IActionResult> GuardarCliente([FromBody] ClienteDTO cliente)
{
    if (cliente == null)
    {
        return BadRequest("El cliente no puede ser nulo.");
    }

    // Validar campos requeridos
    if (string.IsNullOrEmpty(cliente.Nombre))
        return BadRequest("El nombre es requerido.");
    
    if (string.IsNullOrEmpty(cliente.Apellido))
        return BadRequest("El apellido es requerido.");
    
    if (string.IsNullOrEmpty(cliente.Documento))
        return BadRequest("El documento es requerido.");
    
    if (string.IsNullOrEmpty(cliente.TipoDoc))
        return BadRequest("El tipo de documento es requerido.");

    // Mapear el DTO a la entidad de la base de datos
    var nuevoCliente = new Cliente
    {
        Estado = true, // Estado por defecto (activo)
        Password = cliente.Password, // Puede ser null
        Nombre = cliente.Nombre,
        Apellido = cliente.Apellido,
        TipoDoc = cliente.TipoDoc,
        Documento = cliente.Documento,
        Correo = cliente.Correo, // Puede ser null
        Telefono = cliente.Telefono, // Puede ser null
        FechaIngreso = DateTime.Now,
        FechaEliminado = null,
        FechaNacimiento = cliente.FechaNacimiento, // Puede ser null
        Direccion = cliente.Direccion // Puede ser null
    };

    // Guardar en la base de datos
    _context.CLIENTE.Add(nuevoCliente);
    await _context.SaveChangesAsync();

    return Ok(new { success = true, message = "Cliente guardado correctamente." });
}

        // Actualizar un cliente existente
        [HttpPut("actualizar")]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> ActualizarCliente([FromBody] ClienteDTO cliente)
        {
            if (cliente == null)
            {
                return BadRequest("El cliente no puede ser nulo.");
            }

            // Buscar el cliente existente
            var clienteExistente = await _context.CLIENTE.FirstOrDefaultAsync(u => u.IdCliente == cliente.IDCliente);
            if (clienteExistente == null)
            {
                return NotFound("Cliente no encontrado.");
            }

            try
            {
                // Actualizar los campos del cliente
                clienteExistente.Nombre = cliente.Nombre;
                clienteExistente.Apellido = cliente.Apellido;
                clienteExistente.Password = cliente.Password;
                clienteExistente.TipoDoc = cliente.TipoDoc;
                clienteExistente.Documento = cliente.Documento;
                clienteExistente.Correo = cliente.Correo;
                clienteExistente.Telefono = cliente.Telefono ?? null;
                clienteExistente.Direccion = cliente.Direccion; // Agrega este campo

                // Validar y manejar FechaEliminado
                if (cliente.FechaEliminado.HasValue && cliente.FechaEliminado.Value.Year >= 1753)
                {
                    clienteExistente.FechaEliminado = cliente.FechaEliminado;
                }
                else
                {
                    clienteExistente.FechaEliminado = null; // Si la fecha no es válida, establecer como nulo
                }

                // Guardar cambios en la base de datos
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Cliente actualizado correctamente." });
            }
            catch (Exception ex)
            {
                // Manejar errores de base de datos
                return StatusCode(500, new { success = false, message = "Error al actualizar el cliente.", error = ex.Message });
            }
        }

        // Eliminar un cliente por ID
        [HttpDelete("eliminar/{id}")]
         [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> EliminarCliente(int id)
        {
            var result = await _clienteRepository.deleteItem(id);
            if (!result.success)
            {
                return NotFound(result.message);
            }

            return Ok(new { success = true, message = "Cliente desactivado correctamente." });
        }

        // Obtener clientes inactivos
        [Route("inactivos")]
        [Authorize]

        [HttpGet]
        public async Task<IActionResult> GetClientesInactivos(string pSearch = "")
        {
            var clientes = await _clienteRepository.getInactivosList(pSearch);
            return Ok(clientes);
        }

        // Recuperar un cliente inactivo
        [HttpPut("recuperar/{id}")]
        [Authorize(Roles = Roles.Administrador)]

        public async Task<IActionResult> RecuperarCliente(int id)
        {
            var result = await _clienteRepository.RecuperarCliente(id);
            if (!result.success)
            {
                return NotFound(result.message);
            }

            return Ok(new { success = true, message = "Cliente recuperado correctamente." });
        }
    }
}