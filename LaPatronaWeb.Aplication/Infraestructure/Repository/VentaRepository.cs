using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class VentaRepository : IVentaRepository
    {
        protected readonly LaPatronaWeb.Aplication.Infraestructure.Data.ConfigContext _context;

        public VentaRepository(LaPatronaWeb.Aplication.Infraestructure.Data.ConfigContext context)
        {
            _context = context;
        }
        public async Task<List<ReporteVentasPorCategoriaDTO>> GetPlatosYAdicionalesVendidosPorCajaActual(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null)
        {
            try
            {
                 DateTime filtroInicio;
        DateTime? filtroCierre;

        if (fechaInicio.HasValue || fechaFin.HasValue)
        {
            filtroInicio = fechaInicio ?? DateTime.MinValue;
            filtroCierre = fechaFin;
        }
        else
        {
            var cajaAbierta = await _context.CAJA
                .Where(c => c.FechaCierre == null)
                .OrderByDescending(c => c.FechaInicio)
                .FirstOrDefaultAsync();

            if (cajaAbierta == null || !cajaAbierta.FechaInicio.HasValue)
            {
                Console.WriteLine("No hay caja abierta actualmente");
                return new List<ReporteVentasPorCategoriaDTO>();
            }

            filtroInicio = cajaAbierta.FechaInicio.Value;
            filtroCierre = cajaAbierta.FechaCierre;
        }

                // 2. Obtener todas las ventas de la caja actual
                // 2. Obtener todas las ventas de la caja actual
    var ventasEnCaja = await _context.VENTA
        .Where(v => v.Estado == true &&
                v.FechaAbonado >= filtroInicio &&
                (!filtroCierre.HasValue || v.FechaAbonado <= filtroCierre.Value))
        .Select(v => v.IdVenta)
        .ToListAsync();

                if (!ventasEnCaja.Any())
                {
                    return new List<ReporteVentasPorCategoriaDTO>();
                }

                // 3. Obtener los IDs de los pedidos asociados a esas ventas
                var pedidosIds = await _context.DETALLEVENTAPEDIDO
                    .Where(dvp => ventasEnCaja.Contains(dvp.IdVenta))
                    .Select(dvp => dvp.IdPedido)
                    .Distinct()
                    .ToListAsync();

                if (!pedidosIds.Any())
                {
                    return new List<ReporteVentasPorCategoriaDTO>();
                }

                // 4. Obtener TODOS los detalles de pedidos (platos) con sus categorías
                //    SOLO EL PRECIO BASE DEL PLATO, NO EL SUBTOTAL
                var detallesPlatos = await (
                    from dp in _context.DETALLEPEDIDO
                    join p in _context.PLATO on dp.IdPlato equals p.IdPlato
                    join cp in _context.CATEGORIAPLATO on p.IdCategoriaPlato equals cp.IdCategoriaPlato
                    where pedidosIds.Contains(dp.IdPedido) && p.Estado == true
                    select new
                    {
                        dp.IdDetallePedido,
                        dp.IdPlato,
                        dp.Cantidad,
                        // NO USAMOS dp.Subtotal AQUÍ
                        PlatoNombre = p.Nombre,
                        PlatoPrecio = p.Precio,  // Precio base del plato
                        CategoriaId = cp.IdCategoriaPlato,
                        CategoriaNombre = cp.Nombre
                    }
                ).ToListAsync();

                // 5. Obtener TODOS los adicionales de esos detalles de pedido
                var detalleIds = detallesPlatos.Select(dp => dp.IdDetallePedido).Distinct().ToList();

                var detallesAdicionales = await (
                    from dpa in _context.DETALLEPEDIDOADICIONAL
                    join a in _context.ADICIONAL on dpa.IdAdicional equals a.IdAdicional
                    where detalleIds.Contains(dpa.IdDetallePedido) && a.Estado == true
                    select new
                    {
                        dpa.IdDetallePedido,
                        dpa.IdAdicional,
                        dpa.Cantidad,
                        AdicionalNombre = a.Nombre,
                        AdicionalPrecio = a.Precio
                    }
                ).ToListAsync();

                // 6. Agrupar adicionales por detalle
                var adicionalesPorDetalle = detallesAdicionales
                    .GroupBy(da => da.IdDetallePedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                // 7. Construir el reporte agrupado por categoría
                var reportePorCategoria = new Dictionary<string, ReporteVentasPorCategoriaDTO>();

                // PROCESAR PLATOS (SOLO EL PRECIO BASE)
                foreach (var detallePlato in detallesPlatos)
                {
                    if (!reportePorCategoria.ContainsKey(detallePlato.CategoriaNombre))
                    {
                        reportePorCategoria[detallePlato.CategoriaNombre] = new ReporteVentasPorCategoriaDTO
                        {
                            Categoria = detallePlato.CategoriaNombre,
                            IdCategoria = detallePlato.CategoriaId,
                            Items = new List<ItemVendidoDTO>()
                        };
                    }

                    var categoriaReporte = reportePorCategoria[detallePlato.CategoriaNombre];

                    // Buscar si el plato ya existe en la lista de items
                    var itemExistente = categoriaReporte.Items
                        .FirstOrDefault(i => i.IdItem == detallePlato.IdPlato && i.TipoItem == "PLATO");

                    // Calcular monto base del plato SIN adicionales
                    decimal montoBasePlato = detallePlato.PlatoPrecio * detallePlato.Cantidad;

                    if (itemExistente == null)
                    {
                        // Agregar nuevo plato (SOLO PRECIO BASE)
                        categoriaReporte.Items.Add(new ItemVendidoDTO
                        {
                            IdItem = detallePlato.IdPlato,
                            NombreItem = detallePlato.PlatoNombre,
                            TipoItem = "PLATO",
                            Cantidad = detallePlato.Cantidad,
                            MontoUnitario = detallePlato.PlatoPrecio,
                            MontoTotal = montoBasePlato  // SOLO el precio base del plato
                        });
                    }
                    else
                    {
                        // Actualizar plato existente
                        itemExistente.Cantidad += detallePlato.Cantidad;
                        itemExistente.MontoTotal += montoBasePlato;  // SOLO el precio base
                    }

                    // PROCESAR ADICIONALES de este detalle POR SEPARADO
                    if (adicionalesPorDetalle.ContainsKey(detallePlato.IdDetallePedido))
                    {
                        var adicionalesDelDetalle = adicionalesPorDetalle[detallePlato.IdDetallePedido];

                        foreach (var adicional in adicionalesDelDetalle)
                        {
                            // Buscar si el adicional ya existe en la lista de items
                            var itemAdicionalExistente = categoriaReporte.Items
                                .FirstOrDefault(i => i.IdItem == adicional.IdAdicional && i.TipoItem == "ADICIONAL");

                            // El adicional se multiplica por la cantidad del plato
                            int cantidadTotalAdicional = adicional.Cantidad * detallePlato.Cantidad;
                            decimal montoTotalAdicional = adicional.AdicionalPrecio * cantidadTotalAdicional;

                            if (itemAdicionalExistente == null)
                            {
                                // Agregar nuevo adicional
                                categoriaReporte.Items.Add(new ItemVendidoDTO
                                {
                                    IdItem = adicional.IdAdicional,
                                    NombreItem = adicional.AdicionalNombre,
                                    TipoItem = "ADICIONAL",
                                    Cantidad = cantidadTotalAdicional,
                                    MontoUnitario = adicional.AdicionalPrecio,
                                    MontoTotal = montoTotalAdicional
                                });
                            }
                            else
                            {
                                // Actualizar adicional existente
                                itemAdicionalExistente.Cantidad += cantidadTotalAdicional;
                                itemAdicionalExistente.MontoTotal += montoTotalAdicional;
                            }
                        }
                    }
                }

                // 8. Calcular totales por categoría y ordenar
                var resultado = reportePorCategoria.Values.ToList();

                foreach (var categoria in resultado)
                {
                    categoria.TotalItems = categoria.Items.Sum(i => i.Cantidad);
                    categoria.TotalVendido = categoria.Items.Sum(i => i.MontoTotal);

                    // Ordenar items dentro de cada categoría
                    categoria.Items = categoria.Items
                        .OrderBy(i => i.TipoItem == "ADICIONAL" ? 1 : 0)
                        .ThenByDescending(i => i.Cantidad)
                        .ToList();
                }

                // 9. Ordenar categorías por nombre
                resultado = resultado
                    .OrderBy(c => c.Categoria)
                    .ToList();

                return resultado;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPlatosYAdicionalesVendidosPorCajaActual: {ex}");
                Console.WriteLine($"Inner Exception: {ex.InnerException?.Message}");
                return new List<ReporteVentasPorCategoriaDTO>();
            }
        }

        public async Task<List<VentaDTO>> getList(string pSearch = "")
        {
            try
            {
                var query = await _context.VENTA
                    .Where(v => v.Estado &&
                               (v.IdVenta.ToString().Contains(pSearch) ||
                                v.MetodoPago.Contains(pSearch) ||
                                v.BoletaFactura.Contains(pSearch) ||
                                v.IdCaja.ToString().Contains(pSearch)
                                ))

                    .Select(v => new VentaDTO
                    {
                        IdVenta = v.IdVenta,
                        Correlativo = v.Correlativo,
                        Estado = v.Estado,
                        Total = v.Total,
                        MetodoPago = v.MetodoPago,
                        BoletaFactura = v.BoletaFactura,
                        FechaRegistro = v.FechaRegistro,
                        FechaAbonado = v.FechaAbonado,
                        IdCaja = v.IdCaja,
                        PrecioDelivery = v.PrecioDelivery,
                        Descuento = v.Descuento
                    })
                    .ToListAsync();

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new List<VentaDTO>();
            }
        }

        public async Task<List<VentaDTO>> getAllList(string pSearch = "")
        {
            try
            {
                var query = await _context.VENTA
                    .Where(v => v.IdVenta.ToString().Contains(pSearch) ||
                               v.MetodoPago.Contains(pSearch) ||
                               v.BoletaFactura.Contains(pSearch))
                    .Select(v => new VentaDTO
                    {
                        IdVenta = v.IdVenta,
                        Correlativo = v.Correlativo,
                        Estado = v.Estado,
                        Total = v.Total,
                        MetodoPago = v.MetodoPago,
                        BoletaFactura = v.BoletaFactura,
                        FechaRegistro = v.FechaRegistro,
                        FechaAbonado = v.FechaAbonado,
                        IdCaja = v.IdCaja,
                        PrecioDelivery = v.PrecioDelivery,
                        Descuento = v.Descuento
                    })
                    .ToListAsync();

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new List<VentaDTO>();
            }
        }

        public async Task<VentaDTO> getById(int pId)
        {
            try
            {
                var venta = await _context.VENTA
                    .Where(v => v.IdVenta == pId)
                    .Select(v => new VentaDTO
                    {
                        IdVenta = v.IdVenta,
                        Correlativo = v.Correlativo,
                        Estado = v.Estado,
                        Total = v.Total,
                        MetodoPago = v.MetodoPago,
                        BoletaFactura = v.BoletaFactura,
                        FechaRegistro = v.FechaRegistro,
                        FechaAbonado = v.FechaAbonado,
                        IdCaja = v.IdCaja,
                        PrecioDelivery = v.PrecioDelivery,
                        Descuento = v.Descuento
                    })
                    .FirstOrDefaultAsync();

                return venta ?? new VentaDTO();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new VentaDTO();
            }
        }

        public async Task<ResponseCommonDTO> saveItem(VentaDTO pItem)
        {
            try
            {
                var cajaAbierta = await _context.CAJA
            .Where(c => c.FechaCierre == null)
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync();
                // Generar correlativo automático
                var ultimoCorrelativo = await _context.VENTA
                    .OrderByDescending(v => v.Correlativo)
                    .Select(v => v.Correlativo)
                    .FirstOrDefaultAsync();

                // Obtener la FechaRegistro del pedido asociado (versión optimizada)
                var fechaRegistroPedido = DateTime.Now;

                var nuevaVenta = new Venta
                {
                    Correlativo = ultimoCorrelativo + 1,
                    Estado = true,
                    Total = pItem.Total,
                    MetodoPago = pItem.MetodoPago,
                    BoletaFactura = pItem.BoletaFactura,
                    FechaRegistro = fechaRegistroPedido, // Usar la fecha del pedido
                    FechaAbonado = DateTime.Now,
                    IdCaja = cajaAbierta?.IdCaja
                };

                _context.VENTA.Add(nuevaVenta);
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Venta registrada correctamente",
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al registrar venta: {ex.Message}"
                };
            }
        }

        public async Task<ResponseCommonDTO> updateItem(VentaDTO pItem)
        {
            try
            {
                var ventaExistente = await _context.VENTA.FindAsync(pItem.IdVenta);
                if (ventaExistente == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Venta no encontrada"
                    };
                }

                // Actualizar solo campos modificables
                ventaExistente.Estado = pItem.Estado;
                ventaExistente.Total = pItem.Total;
                ventaExistente.MetodoPago = pItem.MetodoPago;
                ventaExistente.BoletaFactura = pItem.BoletaFactura;
                ventaExistente.IdCaja = pItem.IdCaja;

                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Venta actualizada correctamente"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al actualizar venta: {ex.Message}"
                };
            }
        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var venta = await _context.VENTA.FindAsync(pId);
                if (venta == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Venta no encontrada"
                    };
                }

                // Soft delete (cambiar estado a false)
                venta.Estado = false;
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Venta desactivada correctamente"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al desactivar venta: {ex.Message}"
                };
            }
        }

        // Método para obtener propinas por pedido
        public async Task<decimal> ObtenerTotalPropinasPorPedidoAsync(int idPedido)
        {
            try
            {
                var propinas = await _context.PROPINAS
                    .Where(p => p.IdPedido == idPedido && p.MontoPropina > 0)
                    .SumAsync(p => p.MontoPropina);

                return propinas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener propinas: {ex}");
                return 0;
            }
        }

        // Método para obtener total de propinas en período
        public async Task<decimal> ObtenerTotalPropinasEnPeriodoAsync(DateTime? fechaInicio, DateTime? fechaFin)
        {
            try
            {
                var query = _context.PROPINAS
                    .Where(p => p.MontoPropina > 0);

                if (fechaInicio.HasValue)
                {
                    query = query.Where(p => p.FechaPropina >= fechaInicio.Value);
                }

                if (fechaFin.HasValue)
                {
                    query = query.Where(p => p.FechaPropina <= fechaFin.Value);
                }

                return await query.SumAsync(p => p.MontoPropina);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener propinas en período: {ex}");
                return 0;
            }
        }

        // Método modificado: GetVentasPorHora (sin propinas)
        public async Task<List<VentasPorHoraDTO>> GetVentasPorHora(FiltroEstadisticasDTO filtro)
        {
            try
            {
                Console.WriteLine("=== INICIO GetVentasPorHora (NUEVA VERSIÓN) ===");

                // 1. Obtener las ventas dentro del rango de fechas
                var ventasQuery = _context.VENTA
                    .Where(v => v.Estado);

                if (filtro.FechaInicio.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro >= filtro.FechaInicio.Value);
                    Console.WriteLine($"Filtro fecha inicio aplicado: {filtro.FechaInicio.Value}");
                }

                if (filtro.FechaFin.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro <= filtro.FechaFin.Value);
                    Console.WriteLine($"Filtro fecha fin aplicado: {filtro.FechaFin.Value}");
                }

                // 2. Obtener las ventas con información básica
                var ventasPorHora = await ventasQuery
                    .GroupBy(v => new
                    {
                        Fecha = v.FechaRegistro.Date,
                        Hora = v.FechaRegistro.Hour
                    })
                    .Select(g => new VentasPorHoraDTO
                    {
                        Fecha = g.Key.Fecha,
                        Hora = g.Key.Hora,
                        HoraFormato = $"{g.Key.Hora:00}:00 - {(g.Key.Hora + 1):00}:00",
                        TotalComandas = g.Count(),
                        TotalVentas = 0, // Se calculará después
                        Detalles = g.Select(v => new DetalleVentaHoraDTO
                        {
                            IdVenta = v.IdVenta,
                            MetodoPago = v.MetodoPago,
                            FechaRegistro = v.FechaRegistro,
                            TotalOriginal = v.Total, // Guardar el total original para referencia
                            TotalCalculado = 0 // Se calculará después
                        }).ToList()
                    })
                    .OrderBy(x => x.Fecha)
                    .ThenBy(x => x.Hora)
                    .ToListAsync();

                Console.WriteLine($"=== Ventas agrupadas por hora obtenidas ===");
                Console.WriteLine($"Total de horas con ventas: {ventasPorHora.Count}");

                // 3. Obtener todos los pedidos de una vez para optimizar consultas
                var pedidosIds = ventasPorHora
                    .SelectMany(v => v.Detalles.Select(d => d.IdPedido))
                    .Distinct()
                    .ToList();

                Console.WriteLine($"Total de pedidos únicos a procesar: {pedidosIds.Count}");

                // 4. Obtener detalles de pedidos (platos) para todos los pedidos
                var detallesPorPedido = await _context.DETALLEPEDIDO
                    .Where(dp => pedidosIds.Contains(dp.IdPedido))
                    .GroupBy(dp => dp.IdPedido)
                    .Select(g => new
                    {
                        IdPedido = g.Key,
                        TotalPlatos = g.Sum(dp => dp.Subtotal),
                        CantidadPlatos = g.Sum(dp => dp.Cantidad),
                        DetallesPlatos = g.Select(dp => new
                        {
                            dp.IdPlato,
                            dp.Cantidad,
                            dp.Subtotal,
                            PlatoNombre = _context.PLATO
                                .Where(p => p.IdPlato == dp.IdPlato)
                                .Select(p => p.Nombre)
                                .FirstOrDefault()
                        }).ToList()
                    })
                    .ToDictionaryAsync(d => d.IdPedido);

                Console.WriteLine($"Detalles de {detallesPorPedido.Count} pedidos cargados");

                // 5. Calcular totales para cada venta
                int totalVentasProcesadas = 0;
                decimal totalGeneral = 0;
                int ventasConTarjeta = 0;
                decimal totalComisionTarjeta = 0;

                foreach (var ventaHora in ventasPorHora)
                {

                    decimal totalHora = 0;
                    int ventasConTarjetaEnHora = 0;

                    foreach (var detalle in ventaHora.Detalles)
                    {
                        totalVentasProcesadas++;

                        // Buscar los detalles del pedido
                        if (detallesPorPedido.TryGetValue(detalle.IdPedido, out var detallesPedido))
                        {
                            // Calcular total basado en los platos
                            decimal totalPlatos = detallesPedido.TotalPlatos;
                            decimal totalVenta = totalPlatos;

                            // Aplicar 5% extra si el método de pago es tarjeta
                            bool esTarjeta = detalle.MetodoPago != null &&
                                            (detalle.MetodoPago.Contains("tarjeta", StringComparison.OrdinalIgnoreCase) ||
                                             detalle.MetodoPago.Contains("card", StringComparison.OrdinalIgnoreCase) ||
                                             detalle.MetodoPago.Contains("crédito", StringComparison.OrdinalIgnoreCase) ||
                                             detalle.MetodoPago.Contains("débito", StringComparison.OrdinalIgnoreCase));

                            if (esTarjeta)
                            {
                                decimal comision = totalPlatos * 0.05m;
                                totalVenta += comision;
                                ventasConTarjetaEnHora++;
                                ventasConTarjeta++;
                                totalComisionTarjeta += comision;


                            }
                            else
                            {

                            }

                            // Actualizar el detalle
                            detalle.TotalCalculado = totalVenta;
                            detalle.TotalPlatos = totalPlatos;
                            detalle.EsTarjeta = esTarjeta;
                            detalle.ComisionTarjeta = esTarjeta ? totalVenta - totalPlatos : 0;

                            // Información adicional sobre los platos
                            detalle.CantidadPlatos = detallesPedido.CantidadPlatos;
                            detalle.CantidadTiposPlatos = detallesPedido.DetallesPlatos.Count;

                            totalHora += totalVenta;
                        }
                        else
                        {

                        }
                    }

                    // Actualizar el total de la hora
                    ventaHora.TotalVentas = totalHora;
                    totalGeneral += totalHora;


                }


                foreach (var hora in ventasPorHora.Take(5))
                {


                    var ventasTarjeta = hora.Detalles.Count(d => d.EsTarjeta);
                    if (ventasTarjeta > 0)
                    {
                        Console.WriteLine($"  Ventas con tarjeta: {ventasTarjeta}");
                    }
                }

                return ventasPorHora;
            }
            catch (Exception ex)
            {

                if (ex.InnerException != null)
                {

                }
                return new List<VentasPorHoraDTO>();
            }
        }

        public async Task<(List<VentaDTO> Ventas, int TotalCount)> GetVentas(
            int pageNumber,
            int pageSize,
            string pSearch = "",
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null,
            int? idCaja = null)
        {
            try
            {

                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();


                var query = _context.VENTA
                    .Where(v => v.Estado)
                    .AsQueryable();


                if (idCaja.HasValue && idCaja.Value > 0)
                {
                    query = query.Where(v => v.IdCaja == idCaja.Value);
                }

                if (!string.IsNullOrEmpty(pSearch))
                {
                    query = query.Where(v =>
                        v.IdVenta.ToString().Contains(pSearch) ||
                        v.MetodoPago.Contains(pSearch) ||
                        v.BoletaFactura.Contains(pSearch));
                }

                if (fechaInicio.HasValue)
                    query = query.Where(v => v.FechaAbonado >= fechaInicio.Value);

                if (fechaFin.HasValue)
                    query = query.Where(v => v.FechaAbonado <= fechaFin.Value);


                var totalCount = await query.CountAsync();

                var ventas = await query
                    .OrderByDescending(v => v.FechaAbonado)
                    .ThenByDescending(v => v.IdVenta)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(v => new VentaDTO
                    {
                        IdVenta = v.IdVenta,
                        Correlativo = v.Correlativo,
                        Estado = v.Estado,
                        Total = v.Total,
                        MetodoPago = v.MetodoPago,
                        BoletaFactura = v.BoletaFactura,
                        FechaRegistro = v.FechaRegistro,
                        FechaAbonado = v.FechaAbonado,
                        IdCaja = v.IdCaja,
                        IsDelivery = v.IsDelivery,
                        PrecioDelivery = v.PrecioDelivery,
                        Descuento = v.Descuento
                    })
                    .ToListAsync();


                if (ventas.Any())
                {
                    var idsVentas = ventas.Select(v => v.IdVenta).ToList();


                    var todosLosPagos = await _context.DETALLEVENTAPAGO
                        .Where(p => idsVentas.Contains(p.IdVenta))
                        .Select(p => new DetalleVentaPagoDTO
                        {
                            IdVenta = p.IdVenta,
                            MetodoPago = p.MetodoPago,
                            Monto = p.Monto
                        })
                        .ToListAsync();

                    foreach (var venta in ventas)
                    {

                        venta.DetalleVentaPago = todosLosPagos
                            .Where(p => p.IdVenta == venta.IdVenta)
                            .ToList();
                        if (cajaAbierta != null && venta.FechaAbonado.HasValue)
                        {
                            if (cajaAbierta.FechaCierre.HasValue)
                            {
                                venta.EsCajaActual = venta.FechaAbonado.Value >= cajaAbierta.FechaInicio &&
                                                     venta.FechaAbonado.Value <= cajaAbierta.FechaCierre.Value;
                            }
                            else
                            {
                                venta.EsCajaActual = venta.FechaAbonado.Value >= cajaAbierta.FechaInicio;
                            }
                        }
                        else
                        {
                            venta.EsCajaActual = false;
                        }
                    }
                }

                return (ventas, totalCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error crítico en VentasRepository.GetVentas: {ex.Message}");
                return (new List<VentaDTO>(), 0);
            }
        }

        public async Task<int> GetTotalVentasPorCaja(int idCaja)
        {
            try
            {
                return await _context.VENTA
                    .Where(v => v.Estado && v.IdCaja == idCaja)
                    .CountAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al contar ventas: {ex.Message}");
                return 0;
            }
        }

        public async Task<List<PersonalMasProductivoDTO>> GetPersonalMasProductivo(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null)
        {

            /*
            try
            {
                var ventasQuery = _context.VENTA
                    .Where(v => v.Estado);

                if (fechaInicio.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro >= fechaInicio.Value);
                }

                if (fechaFin.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro <= fechaFin.Value);
                }

                var pedidosIds = await ventasQuery
                    .Select(v => v.IdPedido)
                    .Distinct()
                    .ToListAsync();

                var personalProductivo = await _context.PEDIDO
                    .Where(p => pedidosIds.Contains(p.IdPedido))
                    .Join(_context.USUARIO,
                        p => p.IdUsuario,
                        u => u.IdUsuario,
                        (p, u) => new { Pedido = p, Usuario = u })
                    .GroupBy(x => new { 
                        x.Usuario.IdUsuario, 
                        NombreMesero = x.Usuario.Nombre + " " + x.Usuario.Apellido 
                    })
                    .Select(g => new PersonalMasProductivoDTO
                    {
                        IdUsuario = g.Key.IdUsuario,
                        NombreMesero = g.Key.NombreMesero,
                        TotalComandas = g.Count(),
                        TotalVentas = g.Sum(x => x.Pedido.Monto)
                    })
                    .OrderByDescending(p => p.TotalVentas)
                    .ToListAsync();

                // Ajustar totales restando propinas
                foreach (var personal in personalProductivo)
                {
                    // Obtener pedidos de este usuario
                    var pedidosUsuario = await _context.PEDIDO
                        .Where(p => p.IdUsuario == personal.IdUsuario && pedidosIds.Contains(p.IdPedido))
                        .Select(p => p.IdPedido)
                        .ToListAsync();

                    decimal totalPropinas = 0;
                    foreach (var idPedido in pedidosUsuario)
                    {
                        totalPropinas += await ObtenerTotalPropinasPorPedidoAsync(idPedido);
                    }
                    
                    personal.TotalVentas -= totalPropinas;
                }

                return personalProductivo;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPersonalMasProductivo: {ex}");
                return new List<PersonalMasProductivoDTO>();
            }

            */

            return null;
        }


        public async Task<ResponseCommonDTO> FinalizarCobroAsync(FinalizarCobroDTO input)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                try
                {

                    Mesa? mesaEntity = null;
                    if (input.IdMesa > 0)
                    {
                        mesaEntity = await _context.MESA.FirstOrDefaultAsync(m => m.IdMesa == input.IdMesa);
                        if (mesaEntity == null || !mesaEntity.Estado)
                        {
                            return new ResponseCommonDTO { success = false, message = "Error: La mesa indicada no existe o ha sido eliminada del sistema." };
                        }
                    }

                    var pedidosEnDb = await _context.PEDIDO
                        .Where(p => input.IdsPedidos.Contains(p.IdPedido))
                        .ToListAsync();

                    if (pedidosEnDb.Count != input.IdsPedidos.Count)
                    {
                        return new ResponseCommonDTO { success = false, message = "Error: Algunos pedidos ya no existen o fueron eliminados." };
                    }

                    if (pedidosEnDb.Any(p => p.EstadoPedido == "ABONADO"))
                    {
                        return new ResponseCommonDTO { success = false, message = "Error: Uno o más pedidos ya fueron abonados previamente." };
                    }

                    // 2. NUEVO: Validar que ninguno haya sido CANCELADO 
                    if (pedidosEnDb.Any(p => p.EstadoPedido == "CANCELADO"))
                    {
                        var cancelados = pedidosEnDb.Where(p => p.EstadoPedido == "CANCELADO").Select(p => p.IdPedido);
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = $"¡Alerta! Los pedidos [{string.Join(", ", cancelados)}] han sido cancelados recientemente. Por favor, actualice la cuenta."
                        };
                    }

                    // 3. OPCIONAL: Validar que todos estén en un estado cobrable
                    var estadosNoCobrables = new List<string> { "ENVIADO" };
                    if (pedidosEnDb.Any(p => estadosNoCobrables.Contains(p.EstadoPedido)))
                    {
                        return new ResponseCommonDTO { success = false, message = "Hay pedidos que regresaron a cocina nuevamente. Verifique antes de cobrar." };
                    }

                    decimal sumaRealDb = pedidosEnDb.Sum(p => p.Monto);
                    if (Math.Abs(sumaRealDb - input.TotalParcial) > 0.1m)
                    {
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = $"El total ha cambiado (Real: {sumaRealDb}, Enviado: {input.TotalParcial}). Por favor actualice la vista."
                        };
                    }


                    bool existenPedidosNuevos = await _context.PEDIDO
                        .AnyAsync(p => p.IdMesa == input.IdMesa
                                    && !input.IdsPedidos.Contains(p.IdPedido)
                                    && p.EstadoPedido != "ABONADO"
                                    && p.EstadoPedido != "CANCELADO");

                    if (existenPedidosNuevos)
                    {
                        return new ResponseCommonDTO { success = false, message = "¡Alerta! Se han agregado nuevos pedidos a la mesa. Actualice antes de cobrar." };
                    }

                    decimal descuentoVal = input.Descuento ?? 0;
                    decimal deliveryVal = input.PrecioDelivery ?? 0;
                    decimal totalFinalACobrar = sumaRealDb - descuentoVal + deliveryVal;
                    decimal totalPagadoEnMetodos = input.DetallesPago.Sum(x => x.Monto);

                    if (totalFinalACobrar < 0)
                    {
                        return new ResponseCommonDTO { success = false, message = "El descuento no puede ser mayor al total del consumo + delivery." };
                    }

                    if (Math.Abs(totalPagadoEnMetodos - totalFinalACobrar) > 0.1m)
                    {
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = $"Error en el pago: El total a cobrar es {totalFinalACobrar:N2} (incluyendo delivery/descuentos), pero los métodos de pago suman {totalPagadoEnMetodos:N2}."
                        };
                    }

                    int correlativo = 1;
                    if (await _context.VENTA.AnyAsync())
                    {
                        correlativo = await _context.VENTA.MaxAsync(v => v.Correlativo) + 1;
                    }

                    var nuevaVenta = new Venta
                    {
                        Correlativo = correlativo,
                        Estado = true,
                        Total = totalFinalACobrar,
                        MetodoPago = "MIXTO",
                        Descuento = descuentoVal,
                        PrecioDelivery = deliveryVal,
                        BoletaFactura = string.IsNullOrEmpty(input.BoletaFactura) ? "TICKET" : input.BoletaFactura,
                        FechaRegistro = input.FechaRegistro,
                        FechaAbonado = DateTime.Now,
                        IdCaja = input.IdCaja
                    };

                    _context.VENTA.Add(nuevaVenta);
                    await _context.SaveChangesAsync();

                    // Guardar detalles de pago
                    foreach (var pago in input.DetallesPago)
                    {
                        var detallePago = new DetalleVentaPago
                        {
                            IdVenta = nuevaVenta.IdVenta,
                            MetodoPago = pago.Metodo,
                            Monto = pago.Monto,
                            IdCaja = input.IdCaja,
                            FechaRegistro = DateTime.Now
                        };
                        _context.DETALLEVENTAPAGO.Add(detallePago);
                    }

                    // NUEVO: Guardar propina si existe
                    if (input.MontoPropina.HasValue && input.MontoPropina.Value > 0)
                    {
                        // Obtener el ID del usuario (mesero) del primer pedido
                        var primerPedido = pedidosEnDb.First();

                        var nuevaPropina = new Propinas
                        {
                            IdUsuario = primerPedido.IdUsuario,
                            MontoPropina = input.MontoPropina.Value,
                            FechaPropina = DateTime.Now,
                            IdPedido = primerPedido.IdPedido,
                            Estado = true
                        };

                        _context.PROPINAS.Add(nuevaPropina);
                    }

                    // Actualizar pedidos
                    foreach (var pedido in pedidosEnDb)
                    {
                        pedido.EstadoPedido = "ABONADO";
                        pedido.UltModificacion = DateTime.Now;

                        var detalleVentaPedido = new DetalleVentaPedido
                        {
                            IdVenta = nuevaVenta.IdVenta,
                            IdPedido = pedido.IdPedido
                        };
                        _context.DETALLEVENTAPEDIDO.Add(detalleVentaPedido);
                    }

                    // Liberar mesa si no es delivery
                    if (input.IdMesa > 0)
                    {
                        var mesa = await _context.MESA.FindAsync(input.IdMesa);
                        if (mesa != null)
                        {
                            mesa.Habilitado = true;
                            mesa.IdUsuario = null;
                            mesa.Total = 0;
                            _context.MESA.Update(mesa);
                        }
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Cobro exitoso.",
                        data = new { idVenta = nuevaVenta.IdVenta, correlativo = correlativo }
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = "Error interno al procesar el cobro: " + ex.Message };
                }
            });
        }

        public async Task<List<PedidoDTO>> GetPedidosPorVenta(int idVenta)
        {
            try
            {

                var idsPedidosEnVenta = await _context.DETALLEVENTAPEDIDO
                                                .Where(dv => dv.IdVenta == idVenta)
                                                .Select(dv => dv.IdPedido)
                                                .ToListAsync();

                if (!idsPedidosEnVenta.Any()) return new List<PedidoDTO>();
                var query = await (from p in _context.PEDIDO
                                   join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                                   from cliente in clientes.DefaultIfEmpty()
                                   join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                                   join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                                   from mesa in mesas.DefaultIfEmpty()
                                   where idsPedidosEnVenta.Contains(p.IdPedido)
                                   select new PedidoDTO
                                   {
                                       IDPedido = p.IdPedido,
                                       Estado = p.Estado,
                                       EstadoPedido = p.EstadoPedido,
                                       Monto = Convert.ToDecimal(p.Monto),
                                       FechaRegistro = p.FechaRegistro,
                                       FechaEliminado = p.FechaEliminado,
                                       UltModificacion = p.UltModificacion,
                                       nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                       IDUsuario = p.IdUsuario,
                                       Usuario = u.Nombre,
                                       IDCliente = p.IdCliente,
                                       Cliente = cliente != null ? cliente.Nombre : null,

                                       DocumentoCliente = cliente != null ? cliente.Documento : null,
                                       IDMesa = p.IdMesa,
                                       Mesa = mesa != null ? mesa.Nombre : null,
                                       IsDelivery = p.IsDelivery,
                                       IdPedidoPadre = p.IdPedidoPadre,
                                       EsAdicional = p.EsAdicional
                                   }).ToListAsync();
                var detallesPedidos = await (from dp in _context.DETALLEPEDIDO
                                             join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                             join pr in _context.PROMOCION on dp.IdPromocion equals pr.IdPromocion into promociones
                                             from promocion in promociones.DefaultIfEmpty()
                                             join s in _context.SABORES on dp.IdSabor equals s.IdSabor into sabores
                                             from sabor in sabores.DefaultIfEmpty()
                                             where idsPedidosEnVenta.Contains(dp.IdPedido)
                                             select new DetallePedidoDTO
                                             {
                                                 IDDetallePedido = dp.IdDetallePedido,
                                                 Cantidad = dp.Cantidad,
                                                 Subtotal = Convert.ToDecimal(dp.Subtotal),
                                                 Comentario = dp.Comentario,
                                                 IDPedido = dp.IdPedido,
                                                 IDPlato = dp.IdPlato,
                                                 Plato = pl.Nombre,
                                                 Precio = Convert.ToDecimal(pl.Precio),
                                                 IDPromocion = dp.IdPromocion,
                                                 Descuento = promocion != null ? Convert.ToDecimal(promocion.Descuento) : (decimal?)null,
                                                 Promocion = promocion != null ? promocion.Nombre : null,
                                                 IdSabor = dp.IdSabor,
                                                 Sabor = sabor != null ? sabor.Nombre : null,
                                                 TipoPapas = dp.TipoPapas
                                             }).ToListAsync();
                var detalleIds = detallesPedidos.Select(d => d.IDDetallePedido).ToList();

                var detallesAdicionales = await (from dpa in _context.DETALLEPEDIDOADICIONAL
                                                 join a in _context.ADICIONAL on dpa.IdAdicional equals a.IdAdicional
                                                 where detalleIds.Contains(dpa.IdDetallePedido)
                                                 select new DetallePedidoAdicionalDTO
                                                 {
                                                     IDDetallePedidoAdicional = dpa.IdDetallePedidoAdicional,
                                                     Cantidad = dpa.Cantidad,
                                                     IDDetallePedido = dpa.IdDetallePedido,
                                                     IDAdicional = dpa.IdAdicional,
                                                     Adicional = a.Nombre,
                                                     Precio = Convert.ToDecimal(a.Precio)
                                                 }).ToListAsync();

                var detallesPorPedido = detallesPedidos
                    .GroupBy(d => d.IDPedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var adicionalesPorDetalle = detallesAdicionales
                    .GroupBy(d => d.IDDetallePedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var pedido in query)
                {
                    if (detallesPorPedido.TryGetValue(pedido.IDPedido, out var detalles))
                    {
                        pedido.DetallePedido = detalles;

                        foreach (var detalle in pedido.DetallePedido)
                        {
                            if (adicionalesPorDetalle.TryGetValue(detalle.IDDetallePedido, out var adicionales))
                            {
                                detalle.DetallePedidoAdicional = adicionales;
                            }
                            else
                            {
                                detalle.DetallePedidoAdicional = new List<DetallePedidoAdicionalDTO>();
                            }
                        }
                    }
                    else
                    {
                        pedido.DetallePedido = new List<DetallePedidoDTO>();
                    }
                }

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en VentaRepository.GetPedidosPorVenta: {ex}");
                return new List<PedidoDTO>();
            }
        }

        public async Task<List<TotalPorMetodoDTO>> GetTotalesPorCajaAsync(int idCaja)
        {

            var desgloseVentas = await (from d in _context.DETALLEVENTAPAGO
                                        join v in _context.VENTA on d.IdVenta equals v.IdVenta
                                        where d.IdCaja == idCaja && v.Estado == true
                                        group d by d.MetodoPago into g
                                        select new TotalPorMetodoDTO
                                        {
                                            MetodoPago = g.Key,
                                            Total = g.Sum(x => x.Monto),
                                            CantidadTransacciones = g.Count()
                                        }).ToListAsync();

            var montoInicial = await _context.CAJA
                .Where(c => c.IdCaja == idCaja)
                .Select(c => c.MontoInicial)
                .FirstOrDefaultAsync();

            if (montoInicial > 0)
            {
                var itemEfectivo = desgloseVentas.FirstOrDefault(x => x.MetodoPago == "EFECTIVO");

                if (itemEfectivo != null)
                {
                    itemEfectivo.Total += (montoInicial ?? 0);
                }
                else
                {

                    desgloseVentas.Add(new TotalPorMetodoDTO
                    {
                        MetodoPago = "EFECTIVO",
                        Total = (montoInicial ?? 0),
                        CantidadTransacciones = 0
                    });
                }
            }

            return desgloseVentas;
        }
        public async Task<Dictionary<string, decimal>> GetTotalesCajasActualYAnteriorAsync()
        {
            try
            {
                var result = new Dictionary<string, decimal>();

                // 1. Obtener caja actual (abierta)
                var cajaActual = await _context.CAJA
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync(c => c.FechaCierre == null);

                // 2. Obtener última caja cerrada anterior
                var cajaAnterior = await _context.CAJA
                    .Where(c => c.FechaCierre != null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                // 3. Calcular total caja actual (CON propinas)
                if (cajaActual != null && cajaActual.FechaInicio != null)
                {
                    var ventasActual = await _context.VENTA
                        .Where(v => v.Estado &&
                               v.FechaAbonado >= cajaActual.FechaInicio &&
                               (cajaActual.FechaCierre == null || v.FechaAbonado <= cajaActual.FechaCierre))
                        .ToListAsync();

                    decimal totalVentas = ventasActual.Sum(v => v.Total); // ← Total CON propinas
                    // Quitamos el cálculo de propinas
                    // decimal totalPropinas = 0;

                    // Quitamos el loop que calculaba propinas
                    /*
                    foreach (var venta in ventasActual)
                    {
                        totalPropinas += await ObtenerTotalPropinasPorPedidoAsync(venta.IdPedido);
                    }
                    */

                    result["actual"] = totalVentas; // ← NO restamos propinas
                    // Quitamos la propiedad de propinas
                    // result["propinas_actual"] = totalPropinas;
                }
                else
                {
                    result["actual"] = 0;
                }

                // 4. Calcular total caja anterior (CON propinas)
                if (cajaAnterior != null && cajaAnterior.FechaInicio != null)
                {
                    var ventasAnterior = await _context.VENTA
                        .Where(v => v.Estado &&
                               v.FechaAbonado >= cajaAnterior.FechaInicio &&
                               v.FechaAbonado <= cajaAnterior.FechaCierre)
                        .ToListAsync();

                    decimal totalVentas = ventasAnterior.Sum(v => v.Total); // ← Total CON propinas
                    // Quitamos el cálculo de propinas
                    // decimal totalPropinas = 0;

                    // Quitamos el loop que calculaba propinas
                    /*
                    foreach (var venta in ventasAnterior)
                    {
                        totalPropinas += await ObtenerTotalPropinasPorPedidoAsync(venta.IdPedido);
                    }
                    */

                    result["anterior"] = totalVentas; // ← NO restamos propinas
                    // Quitamos la propiedad de propinas
                    // result["propinas_anterior"] = totalPropinas;
                }
                else
                {
                    result["anterior"] = 0;
                }

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTotalesCajasActualYAnteriorAsync: {ex}");
                return new Dictionary<string, decimal>
                {
                    ["actual"] = 0,
                    ["anterior"] = 0
                };
            }
        }

        public async Task<List<ProductoMasVendidoDTO>> GetTop10ProductosMasVendidos(DateTime? fechaInicio, DateTime? fechaFin)
        {  /*
            try
            {

                /*
                var ventasQuery = _context.VENTA
                    .Where(v => v.Estado);

                if (fechaInicio.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro >= fechaInicio.Value);
                }

                if (fechaFin.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro <= fechaFin.Value);
                }

                // 2. Get order IDs from filtered sales
                var ventasIds = await ventasQuery.Select(v => v.IdPedido).ToListAsync();

                // 3. Get order details and join with Plato table
                var productosMasVendidos = await _context.DETALLEPEDIDO
                    .Where(dp => ventasIds.Contains(dp.IdPedido))
                    .Join(_context.PLATO,
                        dp => dp.IdPlato,
                        p => p.IdPlato,
                        (dp, p) => new { Detalle = dp, Plato = p })
                    .GroupBy(x => new { x.Plato.IdPlato, x.Plato.Nombre })
                    .Select(g => new ProductoMasVendidoDTO
                    {
                        IdPlato = g.Key.IdPlato,
                        NombrePlato = g.Key.Nombre,
                        CantidadVendida = g.Sum(x => x.Detalle.Cantidad),
                        TotalVendido = g.Sum(x => x.Detalle.Subtotal)
                    })
                    .OrderByDescending(p => p.CantidadVendida)
                    .Take(10)
                    .ToListAsync();

                return productosMasVendidos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTop10ProductosMasVendidos: {ex}");
                return new List<ProductoMasVendidoDTO>();
            }

            */

            return null;
        }

        // En VentaRepository.cs, agrega este método:
        // En VentaRepository.cs - Método para obtener ventas de caja actual


        public async Task<List<VentaDTO>> GetVentasByCajaActual()
        {

            /*
            try
            {
                // 1. Primero obtener la caja abierta
                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null || !cajaAbierta.FechaInicio.HasValue)
                {
                    return new List<VentaDTO>();
                }

                Console.WriteLine($"=== DEBUG: Caja abierta encontrada ===");
                Console.WriteLine($"ID: {cajaAbierta.IdCaja}");
                Console.WriteLine($"Fecha inicio: {cajaAbierta.FechaInicio}");
                Console.WriteLine($"Fecha cierre: {cajaAbierta.FechaCierre}");

                // 2. Obtener ventas dentro del rango de la caja abierta
                var ventas = await _context.VENTA
                    .Where(v => v.Estado && 
                           v.FechaAbonado >= cajaAbierta.FechaInicio.Value)
                    .OrderByDescending(v => v.FechaAbonado)
                    .Select(v => new VentaDTO
                    {
                        IdVenta = v.IdVenta,
                        Correlativo = v.Correlativo,
                        Estado = v.Estado,
                        Total = v.Total,
                        MetodoPago = v.MetodoPago,
                        BoletaFactura = v.BoletaFactura,
                        FechaRegistro = v.FechaRegistro,
                        FechaAbonado = v.FechaAbonado,
                        IdPedido = v.IdPedido,
                        IdCaja = v.IdCaja, // Agregar esta línea
                        EsCajaActual = true
                    })
                    .ToListAsync();

                Console.WriteLine($"=== DEBUG: Ventas encontradas ===");
                Console.WriteLine($"Total ventas en caja actual: {ventas.Count}");

                foreach (var venta in ventas.Take(5)) // Mostrar solo 5 para debug
                {
                    Console.WriteLine($"Venta ID: {venta.IdVenta}, Fecha: {venta.FechaAbonado}, Total: {venta.Total}");
                }

                return ventas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetVentasByCajaActual: {ex}");
                return new List<VentaDTO>();
            }

            */

            return null;
        }


        public async Task<List<PersonalVentasDTO>> GetPersonalPorVentas(FiltroEstadisticasDTO filtro)
        {

            /*
            try
            {
                var ventasQuery = _context.VENTA
                    .Where(v => v.Estado);

                if (filtro.FechaInicio.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro >= filtro.FechaInicio.Value);
                }

                if (filtro.FechaFin.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro <= filtro.FechaFin.Value);
                }

                var pedidosIds = await ventasQuery
                    .Select(v => v.IdPedido)
                    .Distinct()
                    .ToListAsync();

                IQueryable<PersonalVentasDTO> personalQuery;

                // Si hay filtro por categoría
                if (filtro.IdCategoria.HasValue)
                {
                    personalQuery = _context.PEDIDO
                        .Where(p => pedidosIds.Contains(p.IdPedido))
                        .Join(_context.USUARIO,
                            p => p.IdUsuario,
                            u => u.IdUsuario,
                            (p, u) => new { Pedido = p, Usuario = u })
                        .Join(_context.DETALLEPEDIDO,
                            x => x.Pedido.IdPedido,
                            dp => dp.IdPedido,
                            (x, dp) => new { x.Usuario, x.Pedido, Detalle = dp })
                        .Join(_context.PLATO,
                            x => x.Detalle.IdPlato,
                            p => p.IdPlato,
                            (x, p) => new { x.Usuario, x.Pedido, x.Detalle, Plato = p })
                        .Where(x => x.Plato.IdCategoriaPlato == filtro.IdCategoria.Value)
                        .GroupBy(x => new { x.Usuario.IdUsuario, x.Usuario.Nombre, x.Usuario.Apellido })
                        .Select(g => new PersonalVentasDTO
                        {
                            IdUsuario = g.Key.IdUsuario,
                            NombreMesero = g.Key.Nombre + " " + g.Key.Apellido,
                            TotalComandas = g.Select(x => x.Pedido.IdPedido).Distinct().Count(),
                            TotalVentas = g.Select(x => x.Pedido.IdPedido).Distinct()
                                        .Join(_context.PEDIDO, id => id, p => p.IdPedido, (id, p) => p.Monto)
                                        .Sum(),
                            TotalPlatosVendidos = g.Sum(x => x.Detalle.Cantidad)
                        });
                }
                else
                {
                    // Sin filtro de categoría - versión simplificada
                    personalQuery = _context.PEDIDO
                        .Where(p => pedidosIds.Contains(p.IdPedido))
                        .Join(_context.USUARIO,
                            p => p.IdUsuario,
                            u => u.IdUsuario,
                            (p, u) => new { Pedido = p, Usuario = u })
                        .GroupBy(x => new { x.Usuario.IdUsuario, x.Usuario.Nombre, x.Usuario.Apellido })
                        .Select(g => new PersonalVentasDTO
                        {
                            IdUsuario = g.Key.IdUsuario,
                            NombreMesero = g.Key.Nombre + " " + g.Key.Apellido,
                            TotalComandas = g.Count(),
                            TotalVentas = g.Sum(x => x.Pedido.Monto),
                            TotalPlatosVendidos = _context.DETALLEPEDIDO
                                .Where(dp => g.Select(x => x.Pedido.IdPedido).Contains(dp.IdPedido))
                                .Sum(dp => dp.Cantidad)
                        });
                }

                var resultado = await personalQuery
                    .OrderByDescending(p => p.TotalComandas)
                    .Take(filtro.Top)
                    .ToListAsync();

                // IMPORTANTE: Quitamos completamente el ajuste de propinas
                // Ya que este método debe mostrar totales CON propinas
                /*
                // Ajustar totales restando propinas
                foreach (var personal in resultado)
                {
                    // Obtener pedidos de este usuario
                    var pedidosUsuario = await _context.PEDIDO
                        .Where(p => p.IdUsuario == personal.IdUsuario && pedidosIds.Contains(p.IdPedido))
                        .Select(p => p.IdPedido)
                        .ToListAsync();

                    decimal totalPropinas = 0;
                    foreach (var idPedido in pedidosUsuario)
                    {
                        totalPropinas += await ObtenerTotalPropinasPorPedidoAsync(idPedido);
                    }

                    personal.TotalVentas -= totalPropinas; // ← CORRECCIÓN: solo restar una vez
                }
                

                return resultado;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPersonalPorVentas: {ex}");
                return new List<PersonalVentasDTO>();
            }
           */

            return null;

        }
        public async Task<EstadisticasVentasDTO> GetEstadisticasPlatos(FiltroEstadisticasDTO filtro)

        {

            /*
            try
            {
                var ventasQuery = _context.VENTA
                    .Where(v => v.Estado);

                if (filtro.FechaInicio.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro >= filtro.FechaInicio.Value);
                }

                if (filtro.FechaFin.HasValue)
                {
                    ventasQuery = ventasQuery.Where(v => v.FechaRegistro <= filtro.FechaFin.Value);
                }

                var pedidosIds = await ventasQuery
                    .Select(v => v.IdPedido)
                    .Distinct()
                    .ToListAsync();

                var detallesQuery = _context.DETALLEPEDIDO
                    .Where(dp => pedidosIds.Contains(dp.IdPedido))
                    .Join(_context.PLATO,
                        dp => dp.IdPlato,
                        p => p.IdPlato,
                        (dp, p) => new { Detalle = dp, Plato = p });

                // CORRECCIÓN: Cambiar IdCategoria por IdCategoriaPlato
                if (filtro.IdCategoria.HasValue)
                {
                    detallesQuery = detallesQuery.Where(x => x.Plato.IdCategoriaPlato == filtro.IdCategoria.Value);
                }

                var estadisticas = await detallesQuery
                    .GroupBy(x => 1)
                    .Select(g => new
                    {
                        TotalPlatosVendidos = g.Sum(x => x.Detalle.Cantidad),
                        MontoTotalPlatos = g.Sum(x => x.Detalle.Subtotal)
                    })
                    .FirstOrDefaultAsync();

                var platosMasVendidos = await detallesQuery
                    .GroupBy(x => new { x.Plato.IdPlato, x.Plato.Nombre, x.Plato.IdCategoriaPlato }) // CORRECCIÓN aquí
                    .Select(g => new PlatoVentasDTO
                    {
                        IdPlato = g.Key.IdPlato,
                        NombrePlato = g.Key.Nombre,
                        IdCategoria = g.Key.IdCategoriaPlato, // CORRECCIÓN: mapear correctamente
                        CantidadVendida = g.Sum(x => x.Detalle.Cantidad),
                        TotalVendido = g.Sum(x => x.Detalle.Subtotal)
                    })
                    .OrderByDescending(p => filtro.TipoOrdenamiento == "monto" ? p.TotalVendido : p.CantidadVendida)
                    .Take(filtro.Top)
                    .ToListAsync();

                // Obtener nombres de categorías
                var categorias = await _context.CATEGORIAPLATO.ToDictionaryAsync(c => c.IdCategoriaPlato, c => c.Nombre); // CORRECCIÓN
                foreach (var plato in platosMasVendidos)
                {
                    plato.Categoria = categorias.ContainsKey(plato.IdCategoria) ? categorias[plato.IdCategoria] : "Sin Categoría";
                }

                return new EstadisticasVentasDTO
                {
                    TotalPlatosVendidos = estadisticas?.TotalPlatosVendidos ?? 0,
                    MontoTotalPlatos = estadisticas?.MontoTotalPlatos ?? 0,
                    PlatosMasVendidos = platosMasVendidos
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetEstadisticasPlatos: {ex}");
                return new EstadisticasVentasDTO();
            }

            */
            return null;
        }

        public async Task<List<PersonalVentasDTO>> GetPersonalPorMontoVentas(FiltroEstadisticasDTO filtro)
        {
            try
            {
                var resultado = await GetPersonalPorVentas(filtro);
                return resultado
                    .OrderByDescending(p => p.TotalVentas)
                    .Take(filtro.Top)
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPersonalPorMontoVentas: {ex}");
                return new List<PersonalVentasDTO>();
            }
        }

        public async Task<List<PersonalVentasDTO>> GetPersonalPorCategoria(FiltroEstadisticasDTO filtro)
        {
            try
            {
                if (!filtro.IdCategoria.HasValue)
                {
                    return new List<PersonalVentasDTO>();
                }

                return await GetPersonalPorVentas(filtro);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPersonalPorCategoria: {ex}");
                return new List<PersonalVentasDTO>();
            }
        }

        public async Task<List<PlatoVentasDTO>> GetPlatosPorCategoria(FiltroEstadisticasDTO filtro)
        {
            try
            {
                if (!filtro.IdCategoria.HasValue)
                {
                    return new List<PlatoVentasDTO>();
                }

                var estadisticas = await GetEstadisticasPlatos(filtro);
                return estadisticas.PlatosMasVendidos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPlatosPorCategoria: {ex}");
                return new List<PlatoVentasDTO>();
            }
        }


    }
}