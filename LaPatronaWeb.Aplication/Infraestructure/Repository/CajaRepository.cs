using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class CajaRepository : ICajaRepository
    {
        private readonly ConfigContext _context;

        public CajaRepository(ConfigContext context)
        {
            _context = context;
        }

public async Task<(List<CajaDTO> Cajas, int TotalCount)> GetCajas(
    int pageNumber,
    int pageSize,
    string pSearch = "",
    DateTime? fechaInicio = null,
    DateTime? fechaFin = null)
{
    try
    {
        var query = _context.CAJA.AsQueryable();

        if (!string.IsNullOrEmpty(pSearch))
        {
            query = query.Where(c =>
                c.IdCaja.ToString().Contains(pSearch));
        }

        if (fechaInicio.HasValue)
            query = query.Where(c => c.FechaInicio >= fechaInicio.Value);

        if (fechaFin.HasValue)
            query = query.Where(c => c.FechaInicio <= fechaFin.Value);

        var totalCount = await query.CountAsync();

        var cajas = await query
            .OrderByDescending(c => c.FechaInicio)
            .ThenByDescending(c => c.IdCaja)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CajaDTO
            {
                IDCaja = c.IdCaja,
                FechaInicio = c.FechaInicio,
                FechaCierre = c.FechaCierre,
                Monto = c.Monto,
                Estado = c.Estado,
                MontoInicial = c.MontoInicial,
                MontoPropina = c.MontoPropina,
                VentaNeta = c.VentaNeta,
                MontoYape = c.MontoYape,
                MontoEfectivo = c.MontoEfectivo,
                MontoTarjeta = c.MontoTarjeta,
                MontoPlin = c.MontoPlin
            })
            .ToListAsync();

        return (cajas, totalCount);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error crítico en CajaRepository.GetCajas: {ex.Message}");
        return (new List<CajaDTO>(), 0);
    }
}
        public async Task<List<CajaDTO>> getList(string pSearch = "")
        {
            var query = _context.CAJA.AsQueryable();

            if (!string.IsNullOrEmpty(pSearch))
            {
                query = query.Where(c =>
                    c.IdCaja.ToString().Contains(pSearch) ||
                    (c.FechaInicio.HasValue && c.FechaInicio.Value.ToString().Contains(pSearch)) ||
                    (c.FechaCierre.HasValue && c.FechaCierre.Value.ToString().Contains(pSearch)) ||
                    (c.Monto.HasValue && c.Monto.Value.ToString().Contains(pSearch))
                );
            }

            return await query
                .OrderByDescending(c => c.FechaInicio)
                .Select(c => new CajaDTO
                {
                    IDCaja = c.IdCaja,
                    FechaInicio = c.FechaInicio,
                    FechaCierre = c.FechaCierre,
                    Monto = c.Monto
                })
                .ToListAsync();
        }

        public async Task<CajaDTO> getById(int pId)
        {
            var caja = await _context.CAJA.FindAsync(pId);
            if (caja == null) return null;

            return new CajaDTO
            {
                IDCaja = caja.IdCaja,
                FechaInicio = caja.FechaInicio,
                FechaCierre = caja.FechaCierre,
                Monto = caja.Monto
            };
        }

        public async Task<ResponseCommonDTO> saveItem(CajaDTO pItem)
        {
            try
            {
                // Convertir a hora local explícitamente


                var peruZone = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                var fechaPeru = TimeZoneInfo.ConvertTime(DateTime.Now, peruZone);

                var nuevaCaja = new Caja
                {
                    FechaInicio = fechaPeru,
                    FechaCierre = null,
                    Monto = pItem.MontoInicial,
                    MontoInicial = pItem.MontoInicial
                };

                _context.CAJA.Add(nuevaCaja);
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Caja creada correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al crear caja: {ex.Message}"
                };
            }
        }

        public async Task<List<CajaDTO>> GetCajasPorFechaInicio(DateTime fechaInicio)
        {
            try
            {
                // Buscar cajas que empiecen en la fecha especificada
                var cajas = await _context.CAJA
                    .Where(c => c.FechaInicio.HasValue &&
                               c.FechaInicio.Value.Date == fechaInicio.Date)
                    .OrderByDescending(c => c.FechaInicio)
                    .Select(c => new CajaDTO
                    {
                        IDCaja = c.IdCaja,
                        FechaInicio = c.FechaInicio,
                        FechaCierre = c.FechaCierre,
                        Monto = c.Monto,
                        Estado = c.FechaCierre == null // true = abierta, false = cerrada
                    })
                    .ToListAsync();

                return cajas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetCajasPorFechaInicio: {ex.Message}");
                return new List<CajaDTO>();
            }
        }

        public async Task<List<VentaConDetallesDTO>> GetVentasConDetallesPorCaja(int idCaja)
        {
            return null;
        }


        public async Task<ResponseCommonDTO> updateItem(CajaDTO pItem)
        {
            try
            {
                if (pItem.IDCaja == 0)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "ID de caja no válido"
                    };
                }

                var caja = await _context.CAJA.FindAsync(pItem.IDCaja);
                if (caja == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Caja no encontrada"
                    };
                }

                // Validación de fechas
                if (pItem.FechaCierre.HasValue && pItem.FechaInicio.HasValue &&
                    pItem.FechaCierre < pItem.FechaInicio)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "La fecha de cierre no puede ser anterior a la fecha de inicio"
                    };
                }

                caja.FechaInicio = pItem.FechaInicio ?? caja.FechaInicio;
                caja.FechaCierre = pItem.FechaCierre ?? caja.FechaCierre;
                caja.Monto = pItem.Monto ?? caja.Monto;

                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Caja actualizada correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al actualizar caja: {ex.Message}"
                };
            }
        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var caja = await _context.CAJA.FindAsync(pId);
                if (caja == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Caja no encontrada"
                    };
                }

                _context.CAJA.Remove(caja);
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Caja eliminada correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al eliminar caja: {ex.Message}"
                };
            }
        }
        public async Task<ResponseCommonDTO> PatchCaja(int id, CajaDTO patchDTO)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    var caja = await _context.CAJA.FindAsync(id);
                    //caja.MontoEfectivo, caja.MontoTarjeta, caja.MontoYape
                    if (caja == null) return new ResponseCommonDTO { success = false, message = "Caja no encontrada" };

                    if (patchDTO.FechaCierre.HasValue)
                    {

                        var balanceCaja = await (from dp in _context.DETALLEVENTAPAGO
                                                 join v in _context.VENTA on dp.IdVenta equals v.IdVenta
                                                 where dp.IdCaja == id && v.Estado == true
                                                 group dp by dp.MetodoPago into g
                                                 select new
                                                 {
                                                     Metodo = g.Key,
                                                     Total = g.Sum(x => x.Monto)
                                                 }).ToListAsync();

                        caja.MontoEfectivo = balanceCaja.FirstOrDefault(x => x.Metodo == "EFECTIVO")?.Total ?? 0;
                        caja.MontoTarjeta = balanceCaja.FirstOrDefault(x => x.Metodo == "TARJETA")?.Total ?? 0;
                        caja.MontoYape = balanceCaja.FirstOrDefault(x => x.Metodo == "YAPE")?.Total ?? 0;
                        caja.MontoPlin = balanceCaja.FirstOrDefault(x => x.Metodo == "PLIN")?.Total ?? 0;

                        decimal totalVendido = (caja.MontoEfectivo ?? 0)
                                             + (caja.MontoTarjeta ?? 0)
                                             + (caja.MontoYape ?? 0)
                                             + (caja.MontoPlin ?? 0); 

                        caja.VentaNeta = totalVendido;
                        caja.Monto = caja.MontoInicial + totalVendido;
                        caja.FechaCierre = patchDTO.FechaCierre.Value;
                        caja.Estado = false; // Cerramos la caja lógica (booleano)



                        var pedidosHuerfanos = await _context.PEDIDO
                            .Where(p => p.Estado == true &&
                                        p.EstadoPedido != "ABONADO" &&
                                        p.EstadoPedido != "CANCELADO" &&

                                        p.FechaRegistro >= caja.FechaInicio)
                            .ToListAsync();

                        foreach (var pedido in pedidosHuerfanos)
                        {
                            pedido.EstadoPedido = "CANCELADO";
                            pedido.Estado = false;
                            pedido.UltModificacion = DateTime.Now;

                        }


                        var mesasSucias = await _context.MESA
    .Where(m => m.Estado == true && (m.IdUsuario != null || m.Total > 0))
    .ToListAsync();

                        foreach (var mesa in mesasSucias)
                        {

                            mesa.Estado = true;        // La mesa SIGUE EXISTIENDO en el sistem
                            mesa.IdUsuario = null;     // Esto es lo que la pone "LIBRE" (sin mesero)
                            mesa.Total = 0;            // Reseteamos cuenta
                            mesa.Habilitado = true;
                        }

                        _context.CAJA.Update(caja);

                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();

                        return new ResponseCommonDTO { success = true, message = "Caja cerrada y salón reiniciado correctamente." };
                    }

                    else if (patchDTO.Monto.HasValue)
                    {
                        caja.Monto = patchDTO.Monto.Value;
                        await _context.SaveChangesAsync();
                        await transaction.CommitAsync();
                        return new ResponseCommonDTO { success = true, message = "Monto actualizado." };
                    }

                    return new ResponseCommonDTO { success = false, message = "No se realizaron acciones." };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = $"Error en cierre de caja: {ex.Message}" };
                }
            });
        }


        public async Task<CajaDTO> GetCajaAbierta()
        {
            return await _context.CAJA
                .Where(c => !c.FechaCierre.HasValue)
                .OrderByDescending(c => c.FechaInicio)
                .Select(c => new CajaDTO
                {
                    IDCaja = c.IdCaja,
                    FechaInicio = c.FechaInicio,
                    FechaCierre = c.FechaCierre,
                    Monto = c.Monto,
                    MontoInicial = c.MontoInicial
                })
                .FirstOrDefaultAsync();
        }
        public async Task<CajaDTO> GetUltimaCajaCerrada()
        {
            return await _context.CAJA
                .Where(c => c.FechaCierre.HasValue)
                .OrderByDescending(c => c.FechaCierre)
                .Select(c => new CajaDTO
                {
                    IDCaja = c.IdCaja,
                    FechaInicio = c.FechaInicio,
                    FechaCierre = c.FechaCierre,
                    Monto = c.Monto,
                    MontoInicial = c.MontoInicial,
                    VentaNeta = c.VentaNeta,
                    MontoEfectivo = c.MontoEfectivo,
                    MontoYape = c.MontoYape,
                    MontoTarjeta = c.MontoTarjeta,
                    MontoPropina = c.MontoPropina,
                    MontoPlin = c.MontoPlin
                })
                .FirstOrDefaultAsync();
        }

        public async Task<List<PedidoDTO>> GetPedidosEntregadosDuranteCajaAbierta()
        {
            try
            {
                // 1. Obtener la última caja abierta (sin fecha de cierre)
                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null)
                {
                    Console.WriteLine("No hay cajas abiertas actualmente");
                    return new List<PedidoDTO>();
                }

                Console.WriteLine($"Caja abierta encontrada - ID: {cajaAbierta.IdCaja}, Inicio: {cajaAbierta.FechaInicio}");

                // 2. Consulta principal de pedidos
                var pedidos = await (
                    from p in _context.PEDIDO
                    join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario into usuarios
                    from u in usuarios.DefaultIfEmpty()
                    join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                    from c in clientes.DefaultIfEmpty()
                    join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                    from m in mesas.DefaultIfEmpty()
                    where p.FechaRegistro >= cajaAbierta.FechaInicio
                       && p.EstadoPedido.ToUpper() == "ENTREGADO"
                       && p.Estado == true && p.IsDelivery == false
                    select new PedidoDTO
                    {
                        IDPedido = p.IdPedido,
                        Estado = p.Estado,
                        Monto = p.Monto,
                        FechaRegistro = p.FechaRegistro,
                        UltModificacion = p.UltModificacion,
                        FechaEliminado = p.FechaEliminado,
                        EstadoPedido = p.EstadoPedido,
                        IDUsuario = p.IdUsuario,
                        IDCliente = p.IdCliente,
                        IDMesa = p.IdMesa,
                        Mesa = m != null ? m.Nombre : null,
                        nombreCliente = p.nombreCliente,
                        Usuario = u != null ? u.Nombre : null,
                        Cliente = c != null ? c.Nombre : null
                    })
                    .ToListAsync();

                Console.WriteLine($"Pedidos encontrados: {pedidos.Count}");

                // Si no hay pedidos, retornar lista vacía
                if (!pedidos.Any())
                    return pedidos;

                var pedidoIds = pedidos.Select(p => p.IDPedido).ToList();

                // 3. Consulta de detalles de pedidos con información de sabor
                var detallesPedidos = await (from dp in _context.DETALLEPEDIDO
                                             join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                             join pr in _context.PROMOCION on dp.IdPromocion equals pr.IdPromocion into promociones
                                             from promocion in promociones.DefaultIfEmpty()
                                             join s in _context.SABORES on dp.IdSabor equals s.IdSabor into sabores
                                             from sabor in sabores.DefaultIfEmpty()
                                             where pl.Estado == true && pedidoIds.Contains(dp.IdPedido)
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

                // 4. Consulta de adicionales
                var detallesAdicionales = await (from dpa in _context.DETALLEPEDIDOADICIONAL
                                                 join a in _context.ADICIONAL on dpa.IdAdicional equals a.IdAdicional
                                                 where a.Estado == true && detalleIds.Contains(dpa.IdDetallePedido)
                                                 select new DetallePedidoAdicionalDTO
                                                 {
                                                     IDDetallePedidoAdicional = dpa.IdDetallePedidoAdicional,
                                                     Cantidad = dpa.Cantidad,
                                                     IDDetallePedido = dpa.IdDetallePedido,
                                                     IDAdicional = dpa.IdAdicional,
                                                     Adicional = a.Nombre,
                                                     Precio = Convert.ToDecimal(a.Precio)
                                                 }).ToListAsync();

                // 5. Organizar y asignar detalles y adicionales a los pedidos
                var detallesPorPedido = detallesPedidos
                    .GroupBy(d => d.IDPedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                var adicionalesPorDetalle = detallesAdicionales
                    .GroupBy(d => d.IDDetallePedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                foreach (var pedido in pedidos)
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
                        }
                    }
                }

                return pedidos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPedidosEntregadosDuranteCajaAbierta: {ex}");
                return new List<PedidoDTO>();
            }
        }
        public async Task<decimal> GetTotalPedidosAbonados(int idCaja)
        {
            // Obtener la caja para saber el rango de fechas
            var caja = await _context.CAJA.FindAsync(idCaja);
            if (caja == null || !caja.FechaInicio.HasValue)
            {
                return 0;
            }

            // Calcular el total de pedidos abonados durante esta caja
            var total = await _context.PEDIDO
                .Where(p => p.FechaRegistro >= caja.FechaInicio.Value &&
                           (!caja.FechaCierre.HasValue || p.FechaRegistro <= caja.FechaCierre.Value) &&
                           p.EstadoPedido.ToUpper() == "ABONADO")
                .SumAsync(p => p.Monto);

            return total;
        }
    }
}