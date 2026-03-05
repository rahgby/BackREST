using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using LaPatrona.API.Servces; 
using System.Threading.Tasks;


namespace LaPatrona.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CajaController : ControllerBase
    {
        private readonly IPedidoRepository _pedidoRepository;
        private readonly ICajaRepository _cajaRepository;
        private readonly SseService _sseService;

        public CajaController(ICajaRepository cajaRepository, IPedidoRepository pedidoRepository, SseService sseService)
        {
            _cajaRepository = cajaRepository;
            _pedidoRepository = pedidoRepository;
            _sseService = sseService;

        }

  // Endpoint para buscar cajas por fecha de inicio
        [HttpGet("por-fecha-inicio")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> GetCajasPorFechaInicio([FromQuery] string fechaInicio)
        {
            try
            {
                if (!DateTime.TryParse(fechaInicio, out DateTime fecha))
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "Formato de fecha inválido. Use YYYY-MM-DD"
                    });
                }

                var cajas = await _cajaRepository.GetCajasPorFechaInicio(fecha);
                
                return Ok(new
                {
                    success = true,
                    fecha = fecha.ToString("yyyy-MM-dd"),
                    totalCajas = cajas.Count,
                    cajas = cajas
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener cajas por fecha: {ex.Message}"
                });
            }
        }
[HttpGet("cajas")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
public async Task<IActionResult> GetCajas(
    [FromQuery] int pageNumber,
    [FromQuery] int pageSize,
    [FromQuery] string search = "",
    [FromQuery] string? fechaInicio = null,
    [FromQuery] string? fechaFin = null,
    [FromQuery] string? horaInicio = null,
    [FromQuery] string? horaFin = null)
{
    try
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 10;

        DateTime? fechaInicioDt = null;
        DateTime? fechaFinDt = null;

        if (!string.IsNullOrEmpty(fechaInicio))
        {
            fechaInicioDt = DateTime.Parse(fechaInicio);

            if (!string.IsNullOrEmpty(horaInicio))
            {
                var timeParts = horaInicio.Split(':');
                fechaInicioDt = fechaInicioDt.Value
                    .AddHours(int.Parse(timeParts[0]))
                    .AddMinutes(int.Parse(timeParts[1]));
            }
        }

        if (!string.IsNullOrEmpty(fechaFin))
        {
            fechaFinDt = DateTime.Parse(fechaFin);

            if (!string.IsNullOrEmpty(horaFin))
            {
                var timeParts = horaFin.Split(':');
                fechaFinDt = fechaFinDt.Value
                    .AddHours(int.Parse(timeParts[0]))
                    .AddMinutes(int.Parse(timeParts[1]));
            }
            else
            {
                fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
            }
        }

        var (cajas, totalCount) = await _cajaRepository.GetCajas(
            pageNumber,
            pageSize,
            search,
            fechaInicioDt,
            fechaFinDt);

        return Ok(new
        {
            data = cajas,
            pageNumber,
            pageSize,
            totalCount,
            totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        });
    }
    catch (Exception ex)
    {
        return BadRequest(new ResponseCommonDTO
        {
            success = false,
            message = $"Error al obtener cajas: {ex.Message}"
        });
    }
}
      // Endpoint para obtener ventas con detalles por caja
// Endpoint para obtener ventas con detalles por caja
[HttpGet("{id}/ventas-con-detalles")]
 [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

public async Task<IActionResult> GetVentasConDetallesPorCaja(int id)
{
    try
    {
        var ventasConDetalles = await _cajaRepository.GetVentasConDetallesPorCaja(id);
        
        if (!ventasConDetalles.Any())
        {
            return Ok(new
            {
                success = true,
                message = $"No hay ventas registradas para la caja {id}",
                totalVentas = 0,
                ventas = new List<VentaConDetallesDTO>()
            });
        }

        // Calcular resúmenes
        var totalVentas = ventasConDetalles.Count;
        var totalMonto = ventasConDetalles.Sum(v => v.Venta.Total);
        
        var totalPorMetodoPago = ventasConDetalles
            .GroupBy(v => v.Venta.MetodoPago ?? "SIN METODO")
            .ToDictionary(g => g.Key, g => g.Sum(v => v.Venta.Total));

        return Ok(new
        {
            success = true,
            idCaja = id,
            totalVentas = totalVentas,
            totalMonto = totalMonto,
            totalPorMetodoPago = totalPorMetodoPago,
            ventas = ventasConDetalles
        });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new ResponseCommonDTO
        {
            success = false,
            message = $"Error al obtener ventas con detalles: {ex.Message}"
        });
    }
}

        // Endpoint completo: Caja con todas sus ventas y detalles
        [HttpGet("{id}/resumen-completo")]
         [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> GetResumenCompletoCaja(int id)
        {
            try
            {
                // Obtener la caja
                var caja = await _cajaRepository.getById(id);
                if (caja == null)
                {
                    return NotFound(new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Caja con ID {id} no encontrada"
                    });
                }

                // Obtener ventas con detalles
                var ventasConDetalles = await _cajaRepository.GetVentasConDetallesPorCaja(id);

                // Calcular resúmenes
                var totalVentas = ventasConDetalles.Count;
                var totalMonto = ventasConDetalles.Sum(v => v.Venta.Total);
                
                var totalPorMetodoPago = ventasConDetalles
                    .GroupBy(v => v.Venta.MetodoPago ?? "SIN METODO")
                    .Select(g => new
                    {
                        MetodoPago = g.Key,
                        Total = g.Sum(v => v.Venta.Total),
                        Cantidad = g.Count()
                    })
                    .ToList();

                return Ok(new
                {
                    success = true,
                    caja = new
                    {
                        caja.IDCaja,
                        caja.FechaInicio,
                        caja.FechaCierre,
                        caja.Monto,
                        Estado = caja.FechaCierre == null ? "ABIERTA" : "CERRADA"
                    },
                    resumen = new
                    {
                        TotalVentas = totalVentas,
                        TotalMonto = totalMonto,
                        VentasPorMetodoPago = totalPorMetodoPago
                    },
                    ventas = ventasConDetalles
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener resumen completo: {ex.Message}"
                });
            }
        }

        [HttpGet]
         [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> GetAll([FromQuery] string pSearch = "")
        {
            try
            {
                var cajas = await _cajaRepository.getList(pSearch);
                return Ok(cajas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener cajas: {ex.Message}"
                });
            }
        }

        [HttpGet("{id}")]
        [Authorize]

        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var caja = await _cajaRepository.getById(id);
                if (caja == null)
                {
                    return NotFound(new ResponseCommonDTO
                    {
                        success = false,
                        message = "Caja no encontrada"
                    });
                }
                return Ok(caja);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener caja: {ex.Message}"
                });
            }
        }

      [HttpPost]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> Create([FromBody] CajaDTO cajaDto)
        {
            try
            {
                cajaDto.FechaInicio = cajaDto.FechaInicio ?? DateTime.Now.ToLocalTime();
                
                var result = await _cajaRepository.saveItem(cajaDto);
                if (!result.success)
                {
                    return BadRequest(result);
                }

                // 👉 NOTIFICAR APERTURA DE CAJA
                await _sseService.NotificarAperturaCajaAsync(new
                {
                    idCaja = cajaDto.IDCaja,
                    fechaInicio = cajaDto.FechaInicio,
                    monto = cajaDto.Monto
                });

                return CreatedAtAction(nameof(GetById), new { id = cajaDto.IDCaja }, result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al crear caja: {ex.Message}"
                });
            }
        }
        [HttpPut("{id}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> Update(int id, [FromBody] CajaDTO cajaDto)
        {
            try
            {
                if (id != cajaDto.IDCaja)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "ID de caja no coincide"
                    });
                }

                if (!ModelState.IsValid)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "Datos de caja no válidos"
                    });
                }

                var result = await _cajaRepository.updateItem(cajaDto);
                if (!result.success)
                {
                    return BadRequest(result);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al actualizar caja: {ex.Message}"
                });
            }
        }

        [HttpDelete("{id}")]
         [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _cajaRepository.deleteItem(id);
                if (!result.success)
                {
                    return NotFound(result);
                }
                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al eliminar caja: {ex.Message}"
                });
            }
        }

      [HttpPatch("{id}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> Patch(int id, [FromBody] CajaDTO patchDTO)
        {
            try
            {
                var result = await _cajaRepository.PatchCaja(id, patchDTO);
                if (!result.success)
                {
                    return BadRequest(result);
                }

                // 👉 SI SE CERRÓ LA CAJA, NOTIFICAR
                if (patchDTO.FechaCierre != null)
                {
                    await _sseService.NotificarCierreCajaAsync(new
                    {
                        idCaja = id,
                        fechaCierre = patchDTO.FechaCierre,
                        monto = patchDTO.Monto
                    });
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al actualizar parcialmente la caja: {ex.Message}"
                });
            }
        }



[HttpGet("abierta")]
public async Task<IActionResult> GetCajaAbierta()
{
    var cajaAbierta = await _cajaRepository.GetCajaAbierta();

    if (cajaAbierta == null)
    {
        return Ok(new ResponseCommonDTO
        {
            success = false,
            message = "No hay ninguna caja abierta en este momento.",
            data = null
        });
    }

    return Ok(new ResponseCommonDTO
    {
        success = true,
        message = "Caja abierta recuperada exitosamente.",
        data = cajaAbierta 
    });
}

[HttpGet("pedidos-entregados/caja-abierta")]
 [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

public async Task<IActionResult> GetPedidosEntregadosDuranteCajaAbierta()
{
    try
    {
        var pedidos = await _cajaRepository.GetPedidosEntregadosDuranteCajaAbierta();
        return Ok(pedidos);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new ResponseCommonDTO
        {
            success = false,
            message = $"Error al obtener pedidos entregados: {ex.Message}"
        });
    }
}



[HttpGet("ultima-cerrada")]
 [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]
public async Task<IActionResult> GetUltimaCajaCerrada()
{
    var caja = await _cajaRepository.GetUltimaCajaCerrada();

    if (caja == null)
    {
        return Ok(new ResponseCommonDTO
        {
            success = false,
            message = "No se encontraron registros de cajas cerradas.",
            data = null
        });
    }

    return Ok(new ResponseCommonDTO
    {
        success = true,
        message = "Última caja cerrada recuperada.",
        data = caja
        
    });
}




[HttpGet("{id}/total-pedidos-abonados")]
 [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]

public async Task<IActionResult> GetTotalPedidosAbonados(int id)
{
    try
    {
        var total = await _cajaRepository.GetTotalPedidosAbonados(id);
        return Ok(new { total });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new ResponseCommonDTO
        {
            success = false,
            message = $"Error al calcular total de pedidos abonados: {ex.Message}"
        });
    }
}
    }
}