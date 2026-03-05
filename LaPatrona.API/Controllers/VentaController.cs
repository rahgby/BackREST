using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LaPatrona.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VentaController : ControllerBase
    {
        private readonly IVentaRepository _ventaRepository;

        private readonly ICajaRepository _cajaRepository;


        public VentaController(IVentaRepository ventaRepository,
            ICajaRepository cajaRepository)
        {
            _ventaRepository = ventaRepository;
            _cajaRepository = cajaRepository;
        }

        
      
[HttpGet("reporte-ventas-categoria-caja-actual")]
public async Task<IActionResult> GetReporteVentasPorCategoriaCajaActual(
    [FromQuery] string? fechaInicio = null,
    [FromQuery] string? fechaFin = null,
    [FromQuery] string? horaInicio = null,
    [FromQuery] string? horaFin = null)
{
    try
    {
        DateTime? fechaInicioDt = null;
        DateTime? fechaFinDt = null;

        if (!string.IsNullOrEmpty(fechaInicio))
        {
            fechaInicioDt = DateTime.Parse(fechaInicio);
            if (!string.IsNullOrEmpty(horaInicio))
            {
                var t = horaInicio.Split(':');
                fechaInicioDt = fechaInicioDt.Value.AddHours(int.Parse(t[0])).AddMinutes(int.Parse(t[1]));
            }
        }

        if (!string.IsNullOrEmpty(fechaFin))
        {
            fechaFinDt = DateTime.Parse(fechaFin);
            if (!string.IsNullOrEmpty(horaFin))
            {
                var t = horaFin.Split(':');
                fechaFinDt = fechaFinDt.Value.AddHours(int.Parse(t[0])).AddMinutes(int.Parse(t[1]));
            }
            else
            {
                fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
            }
        }

        var reporte = await _ventaRepository.GetPlatosYAdicionalesVendidosPorCajaActual(fechaInicioDt, fechaFinDt);

        if (reporte == null || !reporte.Any())
        {
            return Ok(new
            {
                success = true,
                message = "No hay ventas registradas en el período seleccionado",
                data = new List<ReporteVentasPorCategoriaDTO>()
            });
        }

        var totalGeneralVendido = reporte.Sum(c => c.TotalVendido);
        var totalItemsVendidos = reporte.Sum(c => c.TotalItems);
        var totalCategorias = reporte.Count;

        var cajaAbierta = await _cajaRepository.GetCajaAbierta();

        return Ok(new
        {
            success = true,
            message = "Reporte generado exitosamente",
            fechaGeneracion = DateTime.Now,
            esFiltroPersonalizado = fechaInicioDt.HasValue || fechaFinDt.HasValue,
            caja = cajaAbierta != null ? new
            {
                id = cajaAbierta.IDCaja,
                fechaApertura = cajaAbierta.FechaInicio,
                montoInicial = cajaAbierta.MontoInicial ?? 0
            } : null,
            resumen = new
            {
                totalCategorias,
                totalItemsVendidos,
                totalGeneralVendido,
                promedioPorCategoria = totalCategorias > 0 ? totalGeneralVendido / totalCategorias : 0
            },
            detallePorCategoria = reporte
        });
    }
    catch (Exception ex)
    {
        return StatusCode(500, new ResponseCommonDTO
        {
            success = false,
            message = $"Error al generar reporte: {ex.Message}",
            data = ex.InnerException?.Message
        });
    }
}
        [HttpGet]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<ActionResult<List<VentaDTO>>> Get(string search = "")
        {
            return await _ventaRepository.getList(search);
        }


        [HttpGet("pedidosPorVenta/{id}")]
        //[Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<ActionResult<List<PedidoDTO>>> GetPedidosPorVenta(int id)
        {
            return await _ventaRepository.GetPedidosPorVenta(id);
        }

        [HttpGet("all")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<ActionResult<List<VentaDTO>>> GetAll(string search = "")
        {
            return await _ventaRepository.getAllList(search);
        }

        [HttpPost("FinalizarCobro")]
        
       [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> FinalizarCobro([FromBody] FinalizarCobroDTO input)
        {
            if (input == null || !input.IdsPedidos.Any())
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = "Datos de venta inválidos o sin pedidos."
                });
            }

            var result = await _ventaRepository.FinalizarCobroAsync(input);

            if (result.success)
            {
                return Ok(result);
            }
            else
            {
                return BadRequest(result);
            }
        }

        [HttpGet("TotalesCaja/{idCaja}")]
        public async Task<IActionResult> GetTotalesPorCaja(int idCaja)
        {
            if (idCaja <= 0) return BadRequest("ID de Caja no válido.");

            try
            {
                var resultado = await _ventaRepository.GetTotalesPorCajaAsync(idCaja);
                
                var respuesta = new 
                {
                    IdCaja = idCaja,
                    TotalGeneral = resultado.Sum(x => x.Total),
                    Desglose = resultado
                };

                return Ok(new ResponseCommonDTO 
                { 
                    success = true, 
                    data = respuesta 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ResponseCommonDTO 
                { 
                    success = false, 
                    message = "Error al generar reporte: " + ex.Message 
                });
            }
        }



        [HttpGet("{id}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<ActionResult<VentaDTO>> GetById(int id)
        {
            var venta = await _ventaRepository.getById(id);
            if (venta == null || venta.IdVenta == 0)
            {
                return NotFound();
            }
            return venta;
        }

        [HttpPost]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
       
        public async Task<IActionResult> Post([FromBody] VentaDTO ventaDto)
        {
            var result = await _ventaRepository.saveItem(ventaDto);
            if (!result.success)
            {
                return BadRequest(result);
            }

            // Obtener todas las ventas y tomar la última (ID más alto)
            var todasVentas = await _ventaRepository.getAllList();
            var ultimaVenta = todasVentas.OrderByDescending(v => v.IdVenta).FirstOrDefault();

            if (ultimaVenta == null)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = "No se pudo obtener la venta creada"
                });
            }

            return CreatedAtAction(nameof(GetById), new { id = ultimaVenta.IdVenta }, result);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> Put(int id, [FromBody] VentaDTO ventaDto)
        {
            if (id != ventaDto.IdVenta)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = "ID de venta no coincide"
                });
            }

            var result = await _ventaRepository.updateItem(ventaDto);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _ventaRepository.deleteItem(id);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpGet("totales-cajas-simples")]
        public async Task<IActionResult> GetTotalesCajasSimples()
        {
            var totales = await _ventaRepository.GetTotalesCajasActualYAnteriorAsync();
            return Ok(totales);
        }

        [HttpGet("ventas")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> GetVentas(
            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] string search = "",
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] string? horaInicio = null,
            [FromQuery] string? horaFin = null, [FromQuery] int? idCaja = null)
        {
            try
            {
                // Validar parámetros
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                DateTime? fechaInicioDt = null;
                DateTime? fechaFinDt = null;

                // Procesar fechas
                if (!string.IsNullOrEmpty(fechaInicio))
                {
                    fechaInicioDt = DateTime.Parse(fechaInicio);

                    // Aplicar hora si está especificada
                    if (!string.IsNullOrEmpty(horaInicio))
                    {
                        var timeParts = horaInicio.Split(':');
                        fechaInicioDt = fechaInicioDt.Value.AddHours(int.Parse(timeParts[0]))
                                                      .AddMinutes(int.Parse(timeParts[1]));
                    }
                }

                if (!string.IsNullOrEmpty(fechaFin))
                {
                    fechaFinDt = DateTime.Parse(fechaFin);

                    // Aplicar hora si está especificada
                    if (!string.IsNullOrEmpty(horaFin))
                    {
                        var timeParts = horaFin.Split(':');
                        fechaFinDt = fechaFinDt.Value.AddHours(int.Parse(timeParts[0]))
                                                    .AddMinutes(int.Parse(timeParts[1]));
                    }
                    else
                    {
                        // Si no hay hora, incluir todo el día
                        fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
                    }
                }

                var (ventas, totalCount) = await _ventaRepository.GetVentas(
                    pageNumber,
                    pageSize,
                    search,
                    fechaInicioDt,
                    fechaFinDt, idCaja);

                return Ok(new
                {
                    data = ventas,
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
                    message = $"Error al obtener ventas: {ex.Message}"
                });
            }
        }

        [HttpGet("total-count")]
[Authorize(Roles = $"{Roles.Administrador},{Roles.Caja},{Roles.Mesero}")] // Ajusta roles según necesites
public async Task<IActionResult> GetTotalVentasCount([FromQuery] int idCaja)
{
    if (idCaja <= 0) return BadRequest("ID de caja inválido");

    var total = await _ventaRepository.GetTotalVentasPorCaja(idCaja);

    // Retornamos un objeto JSON simple
    return Ok(new { totalVentas = total });
}




        [HttpGet("caja-actual")]
        public async Task<IActionResult> GetVentasCajaActual()
        {
            try
            {
                Console.WriteLine("=== SOLICITUD: GetVentasCajaActual ===");

                var ventas = await _ventaRepository.GetVentasByCajaActual();

                // Obtener información de la caja actual
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();

                // Calcular resúmenes
                var resumenMetodos = ventas
                    .GroupBy(v => v.MetodoPago ?? "SIN METODO")
                    .Select(g => new
                    {
                        Metodo = g.Key,
                        Total = g.Sum(v => v.Total),
                        Cantidad = g.Count()
                    })
                    .ToList();

                return Ok(new
                {
                    success = true,
                    caja = cajaAbierta != null ? new
                    {
                        id = cajaAbierta.IDCaja,
                        fechaInicio = cajaAbierta.FechaInicio,
                        fechaCierre = cajaAbierta.FechaCierre,
                        montoInicial = cajaAbierta.Monto
                    } : null,
                    ventas = ventas,
                    resumen = new
                    {
                        totalVentas = ventas.Count,
                        montoTotal = ventas.Sum(v => v.Total),
                        porMetodoPago = resumenMetodos
                    }
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetVentasCajaActual: {ex}");
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener ventas de caja actual: {ex.Message}"
                });
            }
        }
        [HttpGet("personal-mas-productivo")]
        public async Task<IActionResult> GetPersonalMasProductivo(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null)
        {
            try
            {
                DateTime? fechaInicioDt = null;
                DateTime? fechaFinDt = null;

                if (!string.IsNullOrEmpty(fechaInicio))
                {
                    fechaInicioDt = DateTime.Parse(fechaInicio);
                }

                if (!string.IsNullOrEmpty(fechaFin))
                {
                    fechaFinDt = DateTime.Parse(fechaFin);
                    // Incluir todo el día
                    fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
                }

                var personal = await _ventaRepository.GetPersonalMasProductivo(fechaInicioDt, fechaFinDt);
                return Ok(personal);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener personal más productivo: {ex.Message}"
                });
            }
        }

        [HttpGet("top10-productos-mas-vendidos")]
        public async Task<IActionResult> GetTop10ProductosMasVendidos(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null)
        {
            try
            {
                DateTime? fechaInicioDt = null;
                DateTime? fechaFinDt = null;

                if (!string.IsNullOrEmpty(fechaInicio))
                {
                    fechaInicioDt = DateTime.Parse(fechaInicio);
                }

                if (!string.IsNullOrEmpty(fechaFin))
                {
                    fechaFinDt = DateTime.Parse(fechaFin);
                    // Incluir todo el día
                    fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
                }

                var productos = await _ventaRepository.GetTop10ProductosMasVendidos(fechaInicioDt, fechaFinDt);
                return Ok(productos);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener productos más vendidos: {ex.Message}"
                });
            }
        }

        [HttpGet("personal-por-ventas")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}")]
        public async Task<IActionResult> GetPersonalPorVentas(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] int? idCategoria = null,
            [FromQuery] int top = 10)
        {
            try
            {
                var filtro = new FiltroEstadisticasDTO
                {
                    FechaInicio = string.IsNullOrEmpty(fechaInicio) ? null : DateTime.Parse(fechaInicio),
                    FechaFin = string.IsNullOrEmpty(fechaFin) ? null : DateTime.Parse(fechaFin).AddDays(1).AddTicks(-1),
                    IdCategoria = idCategoria,
                    Top = top
                };

                var personal = await _ventaRepository.GetPersonalPorVentas(filtro);
                return Ok(personal);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener personal por ventas: {ex.Message}"
                });
            }
        }

        [HttpGet("personal-por-monto-ventas")]
        public async Task<IActionResult> GetPersonalPorMontoVentas(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] int? idCategoria = null,
            [FromQuery] int top = 10)
        {
            try
            {
                var filtro = new FiltroEstadisticasDTO
                {
                    FechaInicio = string.IsNullOrEmpty(fechaInicio) ? null : DateTime.Parse(fechaInicio),
                    FechaFin = string.IsNullOrEmpty(fechaFin) ? null : DateTime.Parse(fechaFin).AddDays(1).AddTicks(-1),
                    IdCategoria = idCategoria,
                    Top = top
                };

                var personal = await _ventaRepository.GetPersonalPorMontoVentas(filtro);
                return Ok(personal);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener personal por monto de ventas: {ex.Message}"
                });
            }
        }

        [HttpGet("estadisticas-platos")]
        public async Task<IActionResult> GetEstadisticasPlatos(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] int? idCategoria = null,
            [FromQuery] string tipoOrdenamiento = "cantidad",
            [FromQuery] int top = 10)
        {
            try
            {
                var filtro = new FiltroEstadisticasDTO
                {
                    FechaInicio = string.IsNullOrEmpty(fechaInicio) ? null : DateTime.Parse(fechaInicio),
                    FechaFin = string.IsNullOrEmpty(fechaFin) ? null : DateTime.Parse(fechaFin).AddDays(1).AddTicks(-1),
                    IdCategoria = idCategoria,
                    TipoOrdenamiento = tipoOrdenamiento,
                    Top = top
                };

                var estadisticas = await _ventaRepository.GetEstadisticasPlatos(filtro);
                return Ok(estadisticas);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener estadísticas de platos: {ex.Message}"
                });
            }
        }

        [HttpGet("ventas-por-hora")]
        public async Task<IActionResult> GetVentasPorHora(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] string? horaInicio = null,
            [FromQuery] string? horaFin = null)
        {
            try
            {
                DateTime? fechaInicioDt = null;
                DateTime? fechaFinDt = null;

                // Procesar fecha con hora
                if (!string.IsNullOrEmpty(fechaInicio))
                {
                    fechaInicioDt = DateTime.Parse(fechaInicio);
                    if (!string.IsNullOrEmpty(horaInicio))
                    {
                        var timeParts = horaInicio.Split(':');
                        fechaInicioDt = fechaInicioDt.Value.AddHours(int.Parse(timeParts[0]))
                                                      .AddMinutes(int.Parse(timeParts[1]));
                    }
                }

                if (!string.IsNullOrEmpty(fechaFin))
                {
                    fechaFinDt = DateTime.Parse(fechaFin);
                    if (!string.IsNullOrEmpty(horaFin))
                    {
                        var timeParts = horaFin.Split(':');
                        fechaFinDt = fechaFinDt.Value.AddHours(int.Parse(timeParts[0]))
                                                    .AddMinutes(int.Parse(timeParts[1]));
                    }
                    else
                    {
                        fechaFinDt = fechaFinDt.Value.AddDays(1).AddTicks(-1);
                    }
                }

                var filtro = new FiltroEstadisticasDTO
                {
                    FechaInicio = fechaInicioDt,
                    FechaFin = fechaFinDt
                };

                var ventasPorHora = await _ventaRepository.GetVentasPorHora(filtro);
                return Ok(ventasPorHora);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener ventas por hora: {ex.Message}"
                });
            }
        }

        [HttpGet("platos-por-categoria")]
        public async Task<IActionResult> GetPlatosPorCategoria(
            [FromQuery] string? fechaInicio = null,
            [FromQuery] string? fechaFin = null,
            [FromQuery] int idCategoria = 0,
            [FromQuery] string tipoOrdenamiento = "cantidad",
            [FromQuery] int top = 10)
        {
            try
            {
                if (idCategoria == 0)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "El ID de categoría es requerido"
                    });
                }

                var filtro = new FiltroEstadisticasDTO
                {
                    FechaInicio = string.IsNullOrEmpty(fechaInicio) ? null : DateTime.Parse(fechaInicio),
                    FechaFin = string.IsNullOrEmpty(fechaFin) ? null : DateTime.Parse(fechaFin).AddDays(1).AddTicks(-1),
                    IdCategoria = idCategoria,
                    TipoOrdenamiento = tipoOrdenamiento,
                    Top = top
                };

                var platos = await _ventaRepository.GetPlatosPorCategoria(filtro);
                return Ok(platos);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener platos por categoría: {ex.Message}"
                });
            }
        }
    }
}