using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Linq;
using System.Net.Http.Json;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class PedidoRepository : IPedidoRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        private readonly IPlatoRepository _platoRepository;
        private readonly ICategoriaPlatoRepository _categoriaPlatoRepository;

        public PedidoRepository(ConfigContext context, IConfiguration configuration, IPlatoRepository platoRepository, ICategoriaPlatoRepository categoriaPlatoRepository)
        {
            _context = context;
            _categoriaPlatoRepository = categoriaPlatoRepository;
            _configuration = configuration;
            _platoRepository = platoRepository;
        }

        public async Task<PedidoDTO> GetPedidoById(int idPedido)
        {
            try
            {
                // Consulta principal del pedido
                var pedido = await (from p in _context.PEDIDO
                                    join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                                    from cliente in clientes.DefaultIfEmpty()
                                    join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                                    join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                                    from mesa in mesas.DefaultIfEmpty()
                                    where p.IdPedido == idPedido
                                    select new PedidoDTO
                                    {
                                        IDPedido = p.IdPedido,
                                        Estado = p.Estado,
                                        Monto = Convert.ToDecimal(p.Monto),
                                        FechaEliminado = p.FechaEliminado,
                                        FechaRegistro = p.FechaRegistro,
                                        UltModificacion = p.UltModificacion,
                                        nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                        EstadoPedido = p.EstadoPedido,
                                        IDUsuario = p.IdUsuario,
                                        IDCliente = p.IdCliente,
                                        IsDelivery = p.IsDelivery,
                                        Cliente = cliente != null ? cliente.Nombre : null,
                                        Usuario = u.Nombre,
                                        IDMesa = p.IdMesa,
                                        IdPedidoPadre = p.IdPedidoPadre,
                                        EsAdicional = p.EsAdicional,
                                        Mesa = mesa != null ? mesa.Nombre : null
                                    })
                                  .FirstOrDefaultAsync();

                if (pedido == null) return null;

                // Consulta de detalles del pedido
                var detallesPedidos = await (from dp in _context.DETALLEPEDIDO
                                             join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                             join pr in _context.PROMOCION on dp.IdPromocion equals pr.IdPromocion into promociones
                                             from promocion in promociones.DefaultIfEmpty()
                                             join s in _context.SABORES on dp.IdSabor equals s.IdSabor into sabores
                                             from sabor in sabores.DefaultIfEmpty()
                                             where dp.IdPedido == idPedido && pl.Estado == true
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

                // Consulta de adicionales para los detalles
                var detalleIds = detallesPedidos.Select(d => d.IDDetallePedido).ToList();

                var detallesAdicionales = await (from dpa in _context.DETALLEPEDIDOADICIONAL
                                                 join a in _context.ADICIONAL on dpa.IdAdicional equals a.IdAdicional
                                                 where detalleIds.Contains(dpa.IdDetallePedido) && a.Estado == true
                                                 select new DetallePedidoAdicionalDTO
                                                 {
                                                     IDDetallePedidoAdicional = dpa.IdDetallePedidoAdicional,
                                                     Cantidad = dpa.Cantidad,
                                                     IDDetallePedido = dpa.IdDetallePedido,
                                                     IDAdicional = dpa.IdAdicional,
                                                     Adicional = a.Nombre,
                                                     Precio = Convert.ToDecimal(a.Precio)
                                                 }).ToListAsync();

                // Organizar los adicionales por detalle
                var adicionalesPorDetalle = detallesAdicionales
                    .GroupBy(d => d.IDDetallePedido)
                    .ToDictionary(g => g.Key, g => g.ToList());

                // Asignar detalles y adicionales al pedido
                pedido.DetallePedido = detallesPedidos;

                foreach (var detalle in pedido.DetallePedido)
                {
                    if (adicionalesPorDetalle.TryGetValue(detalle.IDDetallePedido, out var adicionales))
                    {
                        detalle.DetallePedidoAdicional = adicionales;
                    }
                }

                return pedido;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetPedidoById: {ex}");
                return null;
            }
        }
        public async Task<List<PedidoDTO>> GetList(string pSearch = "")
        {
            try
            {
                // Consulta principal de pedidos
                var query = await (from p in _context.PEDIDO
                                   join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                                   from cliente in clientes.DefaultIfEmpty()
                                   join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                                   join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                                   from mesa in mesas.DefaultIfEmpty()
                                   where p.Estado == true
                                   select new PedidoDTO
                                   {
                                       IDPedido = p.IdPedido,
                                       Estado = p.Estado,
                                       Monto = Convert.ToDecimal(p.Monto),
                                       FechaEliminado = p.FechaEliminado,
                                       FechaRegistro = p.FechaRegistro,
                                       UltModificacion = p.UltModificacion,
                                       nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                       EstadoPedido = p.EstadoPedido,
                                       IDUsuario = p.IdUsuario,
                                       IDCliente = p.IdCliente,
                                       Cliente = cliente != null ? cliente.Nombre : null,
                                       Usuario = u.Nombre,
                                       IDMesa = p.IdMesa,
                                       IsDelivery = p.IsDelivery,
                                       IdPedidoPadre = p.IdPedidoPadre,
                                       EsAdicional = p.EsAdicional,
                                       Mesa = mesa != null ? mesa.Nombre : null
                                   })
                                 .Where(x => string.IsNullOrEmpty(pSearch) ||
                                       (x.nombreCliente != null && x.nombreCliente.Contains(pSearch)) ||
                                       (x.Cliente != null && x.Cliente.Contains(pSearch)) ||
                               (x.Mesa != null && x.Mesa.Contains(pSearch)))
                                 .ToListAsync();

                var pedidoIds = query.Select(p => p.IDPedido).ToList();

                // Consulta de detalles de pedidos con información de sabor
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

                // Consulta de adicionales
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

                // Organizar y asignar detalles y adicionales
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
                        }
                    }
                }

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetList: {ex}");
                return new List<PedidoDTO>();
            }
        }
public async Task<List<RecuentoPlatosEnviadosDTO>> GetRecuentoPlatosEnviados()
{
    try
    {
        // 1. Obtener la caja actual (abierta)
        var cajaAbierta = await _context.CAJA
            .Where(c => c.FechaCierre == null)
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync();

        if (cajaAbierta == null || !cajaAbierta.FechaInicio.HasValue)
        {
            Console.WriteLine("⚠️ No hay caja abierta actualmente");
            return new List<RecuentoPlatosEnviadosDTO>();
        }

        Console.WriteLine($"✅ Caja actual ID: {cajaAbierta.IdCaja}, Inicio: {cajaAbierta.FechaInicio}");

        // 2. Obtener todos los pedidos ENVIADOS de la caja actual
        var pedidosEnviados = await _context.PEDIDO
            .Where(p => p.Estado == true &&
                       p.EstadoPedido == "ENVIADO" &&
                       p.FechaRegistro >= cajaAbierta.FechaInicio.Value &&
                       (!cajaAbierta.FechaCierre.HasValue || p.FechaRegistro <= cajaAbierta.FechaCierre.Value))
            .Select(p => p.IdPedido)
            .ToListAsync();

        if (!pedidosEnviados.Any())
        {
            Console.WriteLine("⚠️ No hay pedidos enviados en la caja actual");
            return new List<RecuentoPlatosEnviadosDTO>();
        }

        Console.WriteLine($"📋 Pedidos ENVIADOS encontrados: {pedidosEnviados.Count}");

        // 3. Obtener TODOS los detalles de pedidos ENVIADOS y agrupar
        var recuentoPlatos = await (
            from dp in _context.DETALLEPEDIDO
            join p in _context.PLATO on dp.IdPlato equals p.IdPlato
            join s in _context.SABORES on dp.IdSabor equals s.IdSabor into sabores
            from sabor in sabores.DefaultIfEmpty()
            where pedidosEnviados.Contains(dp.IdPedido) && p.Estado == true
            group new { dp, p, sabor } by new 
            { 
                PlatoNombre = p.Nombre,
                Sabor = sabor != null ? sabor.Nombre : null,
                TipoPapas = dp.TipoPapas
            } into g
            select new RecuentoPlatosEnviadosDTO
            {
                NombrePlato = g.Key.PlatoNombre,
                Sabor = g.Key.Sabor,
                TipoPapas = g.Key.TipoPapas,
                CantidadTotal = g.Sum(x => x.dp.Cantidad)
            }
        ).ToListAsync();

        // 4. Ordenar por cantidad descendente
        var resultado = recuentoPlatos
            .OrderByDescending(r => r.CantidadTotal)
            .ThenBy(r => r.NombrePlato)
            .ToList();

        Console.WriteLine($"✅ Recuento generado: {resultado.Count} platos diferentes");
        foreach (var item in resultado)
        {
            Console.WriteLine($"   - {item.NombrePlato}: {item.CantidadTotal} unidades");
        }

        return resultado;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Error en GetRecuentoPlatosEnviados: {ex.Message}");
        Console.WriteLine($"❌ Inner Exception: {ex.InnerException?.Message}");
        return new List<RecuentoPlatosEnviadosDTO>();
    }
}

public async Task<List<PedidoDTO>> GetPedidosCocinaCategoria(string categoria)
{
    try
    {
        // 1. Obtener caja abierta
        var cajaAbierta = await _context.CAJA
            .Where(c => c.FechaCierre == null)
            .OrderByDescending(c => c.FechaInicio)
            .FirstOrDefaultAsync();

        if (cajaAbierta == null) 
            return new List<PedidoDTO>();

        // 2. Obtener ID de la categoría
        var idCategoria = await _context.CATEGORIAPLATO
            .Where(c => c.Nombre.ToUpper() == categoria.ToUpper())
            .Select(c => c.IdCategoriaPlato)
            .FirstOrDefaultAsync();

        if (idCategoria == 0) 
            return new List<PedidoDTO>();

        // 3. Obtener pedidos ENVIADOS y ENTREGADOS que contengan la categoría
        var queryBase = from p in _context.PEDIDO
                        join dp in _context.DETALLEPEDIDO on p.IdPedido equals dp.IdPedido
                        join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                        where p.Estado == true &&
                              p.FechaRegistro >= cajaAbierta.FechaInicio &&
                              (p.EstadoPedido == "ENVIADO" || p.EstadoPedido == "ENTREGADO") &&
                              pl.IdCategoriaPlato == idCategoria
                        select p;

        var pedidosUnicos = await queryBase
            .Distinct()
            .OrderByDescending(p => p.FechaRegistro)
            .ToListAsync();

        var resultado = new List<PedidoDTO>();

        foreach (var p in pedidosUnicos)
        {
            var cliente = await _context.CLIENTE
                .FirstOrDefaultAsync(c => c.IdCliente == p.IdCliente);
            
            var usuario = await _context.USUARIO
                .FirstOrDefaultAsync(u => u.IdUsuario == p.IdUsuario);
            
            var mesa = await _context.MESA
                .FirstOrDefaultAsync(m => m.IdMesa == p.IdMesa);

            var dto = new PedidoDTO
            {
                IDPedido = p.IdPedido,
                Monto = Convert.ToDecimal(p.Monto),
                FechaRegistro = p.FechaRegistro,
                UltModificacion = p.UltModificacion,
                nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                EstadoPedido = p.EstadoPedido,
                Usuario = usuario?.Nombre,
                Mesa = mesa?.Nombre,
                IsDelivery = p.IsDelivery,
                // Solo detalles de la categoría específica
                DetallePedido = await GetDetallesPorPedidoYCategoria(p.IdPedido, idCategoria)
            };
            
            resultado.Add(dto);
        }

        Console.WriteLine($"✅ [COCINA-{categoria}] Retornando {resultado.Count} pedidos");
        return resultado;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ [ERROR] GetPedidosCocinaCategoria({categoria}): {ex.Message}");
        return new List<PedidoDTO>();
    }
}

        public async Task<ResponseCommonDTO> SavePedido(PedidoDTO pItem, int idUsuarioInt, string ipOrigen)
        {
            var executionStrategy = _context.Database.CreateExecutionStrategy();
            return await executionStrategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                try
                {

                    var usuario = await _context.USUARIO.FindAsync(pItem.IDUsuario);
                    if (usuario == null)
                    {
                        return new ResponseCommonDTO { success = false, message = "El usuario no existe" };
                    }
                    var usuariolog = usuario.Nombre;

                    if (pItem.IDCliente.HasValue && pItem.IDCliente.Value != 0)
                    {
                        var cliente = await _context.CLIENTE.FindAsync(pItem.IDCliente.Value);
                        if (cliente == null)
                        {
                            return new ResponseCommonDTO { success = false, message = "El cliente no existe" };
                        }
                        pItem.Cliente = $"{cliente.Nombre} {cliente.Apellido}";
                    }
                    Mesa? mesaEntity = null;
                    bool esAdicionalCalculado = false;
                    int? idPedidoPadreCalculado = null;

                    if (pItem.IDMesa.HasValue && pItem.IDMesa.Value > 0 && !pItem.IsDelivery)
                    {
                        mesaEntity = await _context.MESA.FirstOrDefaultAsync(m => m.IdMesa == pItem.IDMesa.Value);

                        if (mesaEntity == null || !mesaEntity.Estado)
                        {
                            return new ResponseCommonDTO { success = false, message = "La mesa no existe o está inactiva." };
                        }


                        if (mesaEntity.Habilitado)
                        {
                            mesaEntity.Habilitado = false;
                            mesaEntity.IdUsuario = pItem.IDUsuario;
                            mesaEntity.Total = 0;
                            _context.MESA.Update(mesaEntity);
                            await _context.SaveChangesAsync();
                            esAdicionalCalculado = false;
                            idPedidoPadreCalculado = null;
                        }
                        else
                        {

                            if (mesaEntity.IdUsuario != pItem.IDUsuario)
                            {
                                var otroMesero = await _context.USUARIO.FindAsync(mesaEntity.IdUsuario);
                                return new ResponseCommonDTO
                                {
                                    success = false,
                                    message = $"BLOQUEO: La mesa ya es atendida por {otroMesero?.Nombre ?? "otro usuario"}."
                                };
                            }

                            // Buscamos el PEDIDO PADRE activo de esta mesa
                            var pedidoPadreEntity = await _context.PEDIDO
                                .Where(p => p.IdMesa == pItem.IDMesa.Value
                                            && p.EsAdicional == false // Buscamos al Padre
                                            && p.Estado == true
                                            && p.EstadoPedido != "CANCELADO"
                                            && p.EstadoPedido != "ABONADO"
                                            ) // Aseguramos no tomar uno viejo
                                .OrderByDescending(p => p.FechaRegistro)
                                .FirstOrDefaultAsync();

                            if (pedidoPadreEntity != null)
                            {
                                esAdicionalCalculado = true;
                                idPedidoPadreCalculado = pedidoPadreEntity.IdPedido;
                            }
                            else
                            {
                                // CASO RARO: La mesa estaba ocupada pero no se encontró un padre activo.
                                // Tratamos este pedido como nuevo Padre para corregir el flujo.
                                esAdicionalCalculado = false;
                                idPedidoPadreCalculado = null;
                            }
                        }
                    }
                    else
                    {
                        esAdicionalCalculado = false;
                        idPedidoPadreCalculado = null;
                    }

                    if (pItem.DetallePedido != null && pItem.DetallePedido.Any())
                    {
                        foreach (var detalleDto in pItem.DetallePedido)
                        {
                            var stockResponse = await _platoRepository.verificarStock(detalleDto.IDPlato, detalleDto.Cantidad);
                            if (!stockResponse.success)
                            {
                                await transaction.RollbackAsync();
                                return stockResponse;
                            }
                        }
                    }


                    var pedido = new Pedido
                    {
                        Estado = true,
                        EstadoPedido = "ENVIADO",
                        Monto = 0,
                        FechaRegistro = pItem.FechaRegistro,
                        FechaEliminado = pItem.FechaEliminado,
                        UltModificacion = pItem.UltModificacion,
                        nombreCliente = pItem.nombreCliente,
                        IsDelivery = pItem.IsDelivery,
                        IdUsuario = pItem.IDUsuario,
                        IdCliente = pItem.IDCliente,
                        IdMesa = pItem.IDMesa,
                        IdPedidoPadre = idPedidoPadreCalculado,
                        EsAdicional = esAdicionalCalculado,
                    };

                    _context.PEDIDO.Add(pedido);
                    await _context.SaveChangesAsync();
                    decimal montoTotal = 0;
                    if (pItem.DetallePedido != null && pItem.DetallePedido.Any())
                    {
                        foreach (var detalleDto in pItem.DetallePedido)
                        {
                            var plato = await _context.PLATO.FindAsync(detalleDto.IDPlato);
                            if (plato == null)
                            {
                                await transaction.RollbackAsync();
                                return new ResponseCommonDTO { success = false, message = $"Plato con ID {detalleDto.IDPlato} no encontrado" };
                            }

                            if (detalleDto.IdSabor.HasValue && detalleDto.IdSabor.Value != 0)
                            {
                                var sabor = await _context.SABORES.FindAsync(detalleDto.IdSabor.Value);
                                if (sabor == null)
                                {
                                    await transaction.RollbackAsync();
                                    return new ResponseCommonDTO { success = false, message = $"Sabor con ID {detalleDto.IdSabor} no encontrado" };
                                }
                            }
                            var finalStockCheck = await _platoRepository.verificarStock(detalleDto.IDPlato, detalleDto.Cantidad);
                            if (!finalStockCheck.success)
                            {
                                await transaction.RollbackAsync();
                                return finalStockCheck;
                            }

                            plato.Stock -= detalleDto.Cantidad;
                            _context.PLATO.Update(plato);
                            detalleDto.Precio = plato.Precio;
                            detalleDto.Plato = plato.Nombre;
                            detalleDto.Subtotal = plato.Precio * detalleDto.Cantidad;

                            var detalle = new DetallePedido
                            {
                                IdPedido = pedido.IdPedido,
                                IdPlato = detalleDto.IDPlato,
                                Cantidad = detalleDto.Cantidad,
                                Subtotal = detalleDto.Subtotal,
                                Comentario = detalleDto.Comentario,
                                IdPromocion = detalleDto.IDPromocion,
                                IdSabor = detalleDto.IdSabor,
                                TipoPapas = detalleDto.TipoPapas
                            };

                            _context.DETALLEPEDIDO.Add(detalle);
                            await _context.SaveChangesAsync();

                            if (detalleDto.DetallePedidoAdicional != null && detalleDto.DetallePedidoAdicional.Any())
                            {
                                foreach (var adicionalDto in detalleDto.DetallePedidoAdicional)
                                {
                                    var adicional = await _context.ADICIONAL.FindAsync(adicionalDto.IDAdicional);
                                    if (adicional == null)
                                    {
                                        await transaction.RollbackAsync();
                                        return new ResponseCommonDTO { success = false, message = $"Adicional con ID {adicionalDto.IDAdicional} no encontrado" };
                                    }

                                    adicionalDto.Precio = adicional.Precio;
                                    adicionalDto.Adicional = adicional.Nombre;
                                    detalle.Subtotal += adicional.Precio * adicionalDto.Cantidad * detalleDto.Cantidad;

                                    var detalleAdicional = new DetallePedidoAdicional
                                    {
                                        IdDetallePedido = detalle.IdDetallePedido,
                                        IdAdicional = adicionalDto.IDAdicional,
                                        Cantidad = adicionalDto.Cantidad
                                    };

                                    _context.DETALLEPEDIDOADICIONAL.Add(detalleAdicional);
                                }
                                await _context.SaveChangesAsync();
                            }

                            montoTotal += detalle.Subtotal;
                        }
                    }

                    
               
                 

                    var log = new AuditLog
                    {
                        UsuarioId = idUsuarioInt,
                        Accion = "CREAR PEDIDO",
                        Entidad = "PEDIDO",
                        EntidadId = pedido.IdPedido,
                        DatosAnteriores = null,
                        IpOrigen = ipOrigen,
                        FechaHora = DateTime.Now, // O DateTime.UtcNow si manejas zonas horarias
                        UsuarioNombre = usuariolog
                    };

                    // Insertar el log en el mismo Contexto que está en la transacción
                    _context.AUDITLOG.Add(log);


                    pedido.Monto = montoTotal;
                    _context.PEDIDO.Update(pedido);
                    await _context.SaveChangesAsync();
                    pItem.Usuario = $"{usuario.Nombre} {usuario.Apellido}";
                    pItem.Monto = montoTotal;

                    

                    await transaction.CommitAsync();

                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Pedido creado correctamente",
                        data = new { usuario = pItem.Usuario, idPedido = pedido.IdPedido }
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Error al crear el pedido: {ex.Message}",
                    };
                }
            });
        }


        public async Task<ResponseCommonDTO> CrearDelivery(DeliveryPagadoRequestDTO input)
        {
            var pItem = input.Pedido;
            var cobro = input.Cobro;

            var executionStrategy = _context.Database.CreateExecutionStrategy();

            return await executionStrategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {

                    var usuario = await _context.USUARIO.FindAsync(pItem.IDUsuario);
                    if (usuario == null)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO { success = false, message = "El usuario no existe." };
                    }

                    if (pItem.IDCliente.HasValue && pItem.IDCliente.Value != 0)
                    {
                        var cliente = await _context.CLIENTE.FindAsync(pItem.IDCliente.Value);
                        if (cliente == null)
                        {
                            await transaction.RollbackAsync();
                            return new ResponseCommonDTO { success = false, message = "El cliente no existe." };
                        }
                        pItem.Cliente = $"{cliente.Nombre} {cliente.Apellido}";
                    }

                    // Verificación inicial de stock rápida
                    if (pItem.DetallePedido != null && pItem.DetallePedido.Any())
                    {
                        foreach (var detalleDto in pItem.DetallePedido)
                        {
                            var stockResponse = await _platoRepository.verificarStock(detalleDto.IDPlato, detalleDto.Cantidad);
                            if (!stockResponse.success)
                            {
                                await transaction.RollbackAsync();
                                return stockResponse;
                            }
                        }
                    }

                    var pedido = new Pedido
                    {
                        Estado = true,
                        EstadoPedido = "ENVIADO",
                        IsDelivery = true,

                        Monto = 0,
                        FechaRegistro = pItem.FechaRegistro,
                        UltModificacion = DateTime.Now,
                        nombreCliente = pItem.nombreCliente,
                        IdUsuario = pItem.IDUsuario,
                        IdCliente = pItem.IDCliente,
                        IdMesa = null, // Delivery no lleva mesa
                        IdPedidoPadre = pItem.IdPedidoPadre,
                        EsAdicional = pItem.EsAdicional
                    };

                    _context.PEDIDO.Add(pedido);
                    await _context.SaveChangesAsync(); // Se guarda temporalmente en RAM de SQL para generar el IdPedido

                    decimal montoTotal = 0;

                    // Procesamiento de detalles y descuento real de stock
                    if (pItem.DetallePedido != null && pItem.DetallePedido.Any())
                    {
                        foreach (var detalleDto in pItem.DetallePedido)
                        {
                            var plato = await _context.PLATO.FindAsync(detalleDto.IDPlato);
                            if (plato == null)
                            {
                                await transaction.RollbackAsync();
                                return new ResponseCommonDTO { success = false, message = $"Plato con ID {detalleDto.IDPlato} no encontrado." };
                            }

                            if (detalleDto.IdSabor.HasValue && detalleDto.IdSabor.Value != 0)
                            {
                                var sabor = await _context.SABORES.FindAsync(detalleDto.IdSabor.Value);
                                if (sabor == null)
                                {
                                    await transaction.RollbackAsync();
                                    return new ResponseCommonDTO { success = false, message = $"Sabor ID {detalleDto.IdSabor} no encontrado." };
                                }
                            }

                            // Segunda validación de stock por concurrencia
                            var finalStockCheck = await _platoRepository.verificarStock(detalleDto.IDPlato, detalleDto.Cantidad);
                            if (!finalStockCheck.success)
                            {
                                await transaction.RollbackAsync();
                                return finalStockCheck; // Cancelar todo si alguien compró el plato en el último milisegundo
                            }


                            plato.Stock -= detalleDto.Cantidad;
                            _context.PLATO.Update(plato);

                            detalleDto.Subtotal = plato.Precio * detalleDto.Cantidad;

                            var detalle = new DetallePedido
                            {
                                IdPedido = pedido.IdPedido,
                                IdPlato = detalleDto.IDPlato,
                                Cantidad = detalleDto.Cantidad,
                                Subtotal = detalleDto.Subtotal,
                                Comentario = detalleDto.Comentario,
                                IdPromocion = detalleDto.IDPromocion,
                                IdSabor = detalleDto.IdSabor,
                                TipoPapas = detalleDto.TipoPapas
                            };

                            _context.DETALLEPEDIDO.Add(detalle);
                            await _context.SaveChangesAsync();

                            if (detalleDto.DetallePedidoAdicional != null && detalleDto.DetallePedidoAdicional.Any())
                            {
                                foreach (var adicionalDto in detalleDto.DetallePedidoAdicional)
                                {
                                    var adicional = await _context.ADICIONAL.FindAsync(adicionalDto.IDAdicional);
                                    if (adicional == null)
                                    {
                                        await transaction.RollbackAsync();
                                        return new ResponseCommonDTO { success = false, message = $"Adicional ID {adicionalDto.IDAdicional} no encontrado." };
                                    }

                                    detalle.Subtotal += adicional.Precio * adicionalDto.Cantidad * detalleDto.Cantidad;

                                    var detalleAdicional = new DetallePedidoAdicional
                                    {
                                        IdDetallePedido = detalle.IdDetallePedido,
                                        IdAdicional = adicionalDto.IDAdicional,
                                        Cantidad = adicionalDto.Cantidad
                                    };
                                    _context.DETALLEPEDIDOADICIONAL.Add(detalleAdicional);
                                }
                                await _context.SaveChangesAsync();
                            }

                            montoTotal += detalle.Subtotal;
                        }
                    }

                    pedido.Monto = montoTotal;
                    _context.PEDIDO.Update(pedido);
                    await _context.SaveChangesAsync();



                    if (Math.Abs(montoTotal - cobro.TotalParcial) > 0.1m)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = $"Seguridad: El subtotal de platos (S/ {montoTotal}) no coincide con el enviado (S/ {cobro.TotalParcial})."
                        };
                    }


                    decimal descuentoVal = cobro.Descuento ?? 0;
                    decimal deliveryVal = cobro.PrecioDelivery ?? 0;
                    decimal totalFinalACobrar = montoTotal - descuentoVal + deliveryVal;
                    if (totalFinalACobrar < 0)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO { success = false, message = "El descuento no puede superar al total." };
                    }

                    decimal totalPagado = cobro.DetallesPago.Sum(x => x.Monto);
                    if (Math.Abs(totalPagado - totalFinalACobrar) > 0.1m)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = $"Error en pago: El total es {totalFinalACobrar:N2} pero los pagos suman {totalPagado:N2}."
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
                        Descuento = descuentoVal,
                        PrecioDelivery = deliveryVal,
                        MetodoPago = "MIXTO",
                        BoletaFactura = string.IsNullOrEmpty(cobro.BoletaFactura) ? "TICKET" : cobro.BoletaFactura,
                        FechaRegistro = cobro.FechaRegistro,
                        FechaAbonado = DateTime.Now,
                        IdCaja = cobro.IdCaja,
                        IsDelivery = true
                    };

                    _context.VENTA.Add(nuevaVenta);
                    await _context.SaveChangesAsync();

                    foreach (var pago in cobro.DetallesPago)
                    {
                        var detallePago = new DetalleVentaPago
                        {
                            IdVenta = nuevaVenta.IdVenta, // Enlace manual
                            MetodoPago = pago.Metodo,
                            Monto = pago.Monto,
                            IdCaja = cobro.IdCaja,
                            FechaRegistro = DateTime.Now
                        };
                        _context.DETALLEVENTAPAGO.Add(detallePago);
                    }

                    var detalleVentaPedido = new DetalleVentaPedido
                    {
                        IdVenta = nuevaVenta.IdVenta,   // Enlace manual
                        IdPedido = pedido.IdPedido      // Enlace manual
                    };
                    _context.DETALLEVENTAPEDIDO.Add(detalleVentaPedido);

                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();

                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Delivery y cobro procesados exitosamente en una sola transacción.",
                        data = new
                        {
                            idPedido = pedido.IdPedido,
                            idVenta = nuevaVenta.IdVenta,
                            correlativo = correlativo,
                            monto = montoTotal
                        }
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Error catastrófico evitado al procesar el delivery: {ex.Message}"
                    };
                }
            });
        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var pedido = await _context.PEDIDO.FindAsync(pId);
                if (pedido == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "El Pedido no existe"
                    };
                }

                pedido.Estado = false;
                pedido.FechaEliminado = DateTime.Now;

                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Pedido desactivado correctamente"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO
                {
                    success = false,
                    message = ex.Message
                };
            }
        }

        public async Task<ResponseCommonDTO> AddDetallePedido(DetallePedidoDTO detalle)
        {
            try
            {
                var pedidoExists = await _context.PEDIDO.AnyAsync(p => p.IdPedido == detalle.IDPedido);
                if (!pedidoExists)
                {
                    return new ResponseCommonDTO { success = false, message = "El pedido no existe" };
                }

                var plato = await _context.PLATO.FindAsync(detalle.IDPlato);
                if (plato == null || !plato.Estado)
                {
                    return new ResponseCommonDTO { success = false, message = "El plato no existe o no está disponible" };
                }

                if (plato.Precio <= 0)
                {
                    return new ResponseCommonDTO { success = false, message = "El precio del plato debe ser mayor a cero" };
                }

                // Validar sabor si se proporciona
                if (detalle.IdSabor.HasValue && detalle.IdSabor.Value != 0)
                {
                    var sabor = await _context.SABORES.FindAsync(detalle.IdSabor.Value);
                    if (sabor == null || !sabor.Estado)
                    {
                        return new ResponseCommonDTO { success = false, message = "El sabor no existe o no está disponible" };
                    }
                }

                decimal subtotal = plato.Precio * detalle.Cantidad;

                var nuevoDetalle = new DetallePedido
                {
                    IdPedido = detalle.IDPedido,
                    IdPlato = detalle.IDPlato,
                    IdPromocion = detalle.IDPromocion,
                    Cantidad = detalle.Cantidad,
                    Subtotal = subtotal,
                    Comentario = detalle.Comentario,
                    IdSabor = detalle.IdSabor,
                    TipoPapas = detalle.TipoPapas
                };

                _context.DETALLEPEDIDO.Add(nuevoDetalle);
                await _context.SaveChangesAsync();

                if (detalle.DetallePedidoAdicional != null && detalle.DetallePedidoAdicional.Any())
                {
                    foreach (var adicional in detalle.DetallePedidoAdicional)
                    {
                        var adicionalInfo = await _context.ADICIONAL.FindAsync(adicional.IDAdicional);
                        if (adicionalInfo == null)
                        {
                            return new ResponseCommonDTO { success = false, message = $"El adicional con ID {adicional.IDAdicional} no existe" };
                        }

                        if (adicionalInfo.Precio <= 0)
                        {
                            return new ResponseCommonDTO { success = false, message = "El precio del adicional debe ser mayor a cero" };
                        }

                        var nuevoAdicional = new DetallePedidoAdicional
                        {
                            IdDetallePedido = nuevoDetalle.IdDetallePedido,
                            IdAdicional = adicional.IDAdicional,
                            Cantidad = adicional.Cantidad
                        };
                        _context.DETALLEPEDIDOADICIONAL.Add(nuevoAdicional);

                        nuevoDetalle.Subtotal += adicionalInfo.Precio * adicional.Cantidad;
                    }
                    await _context.SaveChangesAsync();
                }

                await ActualizarMontoPedido(detalle.IDPedido);

                return new ResponseCommonDTO { success = true, message = "Detalle agregado correctamente" };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }

        public async Task<ResponseCommonDTO> RemoveDetallePedido(int idDetalle)
        {
            try
            {
                var detalle = await _context.DETALLEPEDIDO.FindAsync(idDetalle);
                if (detalle == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El detalle no existe" };
                }

                int idPedido = detalle.IdPedido;

                var adicionales = _context.DETALLEPEDIDOADICIONAL.Where(a => a.IdDetallePedido == idDetalle);
                _context.DETALLEPEDIDOADICIONAL.RemoveRange(adicionales);

                _context.DETALLEPEDIDO.Remove(detalle);
                await _context.SaveChangesAsync();

                await ActualizarMontoPedido(idPedido);

                return new ResponseCommonDTO { success = true, message = "Detalle eliminado correctamente" };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }

        public async Task<ResponseCommonDTO> UpdateDetallePedido(DetallePedidoDTO detalle)
        {
            try
            {
                var detalleExistente = await _context.DETALLEPEDIDO.FindAsync(detalle.IDDetallePedido);
                if (detalleExistente == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El detalle no existe" };
                }

                var plato = await _context.PLATO.FindAsync(detalle.IDPlato);
                if (plato == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El plato no existe" };
                }

                if (plato.Precio <= 0)
                {
                    return new ResponseCommonDTO { success = false, message = "El precio del plato debe ser mayor a cero" };
                }

                // Validar sabor si se proporciona
                if (detalle.IdSabor.HasValue && detalle.IdSabor.Value != 0)
                {
                    var sabor = await _context.SABORES.FindAsync(detalle.IdSabor.Value);
                    if (sabor == null || !sabor.Estado)
                    {
                        return new ResponseCommonDTO { success = false, message = "El sabor no existe o no está disponible" };
                    }
                }

                decimal nuevoSubtotal = plato.Precio * detalle.Cantidad;

                detalleExistente.IdPlato = detalle.IDPlato;
                detalleExistente.IdPromocion = detalle.IDPromocion;
                detalleExistente.Cantidad = detalle.Cantidad;
                detalleExistente.Subtotal = nuevoSubtotal;
                detalleExistente.Comentario = detalle.Comentario;
                detalleExistente.IdSabor = detalle.IdSabor;
                detalleExistente.TipoPapas = detalle.TipoPapas;

                var adicionalesExistentes = _context.DETALLEPEDIDOADICIONAL.Where(a => a.IdDetallePedido == detalle.IDDetallePedido);
                _context.DETALLEPEDIDOADICIONAL.RemoveRange(adicionalesExistentes);

                if (detalle.DetallePedidoAdicional != null && detalle.DetallePedidoAdicional.Any())
                {
                    foreach (var adicional in detalle.DetallePedidoAdicional)
                    {
                        var adicionalInfo = await _context.ADICIONAL.FindAsync(adicional.IDAdicional);
                        if (adicionalInfo == null)
                        {
                            return new ResponseCommonDTO { success = false, message = $"El adicional con ID {adicional.IDAdicional} no existe" };
                        }

                        if (adicionalInfo.Precio <= 0)
                        {
                            return new ResponseCommonDTO { success = false, message = "El precio del adicional debe ser mayor a cero" };
                        }

                        _context.DETALLEPEDIDOADICIONAL.Add(new DetallePedidoAdicional
                        {
                            IdDetallePedido = detalle.IDDetallePedido,
                            IdAdicional = adicional.IDAdicional,
                            Cantidad = adicional.Cantidad
                        });

                        detalleExistente.Subtotal += adicionalInfo.Precio * adicional.Cantidad;
                    }
                }

                await _context.SaveChangesAsync();

                await ActualizarMontoPedido(detalleExistente.IdPedido);

                return new ResponseCommonDTO { success = true, message = "Detalle actualizado correctamente" };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }

        public async Task<(List<MesaCardDTO> Mesas, int TotalCount)> GetMisMesasResumen(
     int idUsuario,
     int pageNumber,
     int pageSize,
     string pSearch) // <--- Nuevo parámetro
        {
            try
            {
                var query = _context.MESA
                    .Where(m => m.IdUsuario == idUsuario
                                && !m.Habilitado // Ocupada
                                && m.Estado);    // Existe

                if (!string.IsNullOrEmpty(pSearch))
                {
                    pSearch = pSearch.Trim();
                    query = query.Where(m => m.Nombre.Contains(pSearch));
                }

                var totalCount = await query.CountAsync();
                if (totalCount == 0) return (new List<MesaCardDTO>(), 0);
                var data = await query
                    .OrderBy(m => m.Nombre)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .Select(m => new MesaCardDTO
                    {
                        IdMesa = m.IdMesa,
                        NombreMesa = m.Nombre,
                        TotalCalculado = _context.PEDIDO
                            .Where(p => p.IdMesa == m.IdMesa
                                        && p.Estado
                                        && p.EstadoPedido != "CANCELADO"
                                        && p.EstadoPedido != "ABONADO")
                            .Sum(p => (decimal?)p.Monto) ?? 0,


                        TienePedidosEnCocina = _context.PEDIDO
                            .Any(p => p.IdMesa == m.IdMesa
                                      && p.Estado
                                      && (p.EstadoPedido == "ENVIADO" || p.EstadoPedido == "PENDIENTE")),


                        HoraInicio = _context.PEDIDO
                            .Where(p => p.IdMesa == m.IdMesa && p.Estado)
                            .OrderBy(p => p.FechaRegistro)
                            .Select(p => p.FechaRegistro)
                            .FirstOrDefault()
                            .ToString("HH:mm"),
                        CantidadPedidos = _context.PEDIDO
    .Count(p => p.IdMesa == m.IdMesa
                && p.Estado // Que no esté eliminado lógicamente
                && p.EstadoPedido != "CANCELADO" // <--- CRÍTICO
                && p.EstadoPedido != "ABONADO")  // <--- CRÍTICO
                    })
                    .ToListAsync();

                return (data, totalCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error GetMisMesasResumen: {ex.Message}");
                return (new List<MesaCardDTO>(), 0);
            }
        }
        public async Task<ResumenCuentaDTO> GetResumenPorMesa(int idMesa)
        {

            var pedidosQuery = await _context.PEDIDO
                .Where(p => p.IdMesa == idMesa
                            && p.Estado == true
                            && p.EstadoPedido != "ABONADO"
                            && p.EstadoPedido != "CANCELADO")
                .ToListAsync();

            if (!pedidosQuery.Any()) return null;

            bool hayPendientes = pedidosQuery.Any(p => p.EstadoPedido == "ENVIADO" || p.EstadoPedido == "PENDIENTE");
            var idsPedidos = pedidosQuery.Select(p => p.IdPedido).ToList();
            var detallesQuery = await (from dp in _context.DETALLEPEDIDO
                                       join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                       where idsPedidos.Contains(dp.IdPedido)
                                       select new
                                       {
                                           dp,
                                           NombrePlato = pl.Nombre,
                                           PrecioPlato = pl.Precio,


                                       }).ToListAsync();

            var idsDetalles = detallesQuery.Select(x => x.dp.IdDetallePedido).ToList();

            var adicionalesQuery = await (from da in _context.DETALLEPEDIDOADICIONAL
                                          join ad in _context.ADICIONAL on da.IdAdicional equals ad.IdAdicional
                                          where idsDetalles.Contains(da.IdDetallePedido)
                                          select new
                                          {
                                              da,
                                              NombreAdicional = ad.Nombre,
                                              PrecioAdicional = ad.Precio
                                          }).ToListAsync();

            var diccionarioSabores = await _context.SABORES
           .Where(s => s.Estado)
           .ToDictionaryAsync(s => s.IdSabor, s => s.Nombre);

            var resumen = new ResumenCuentaDTO
            {
                IdMesa = idMesa,
                NombreMesa = $"Mesa {idMesa}",

                TotalGeneral = pedidosQuery
                    .Where(p => p.EstadoPedido == "ENTREGADO" || p.EstadoPedido == "ENVIADO")
                    .Sum(p => p.Monto),

                TienePedidosEnCocina = hayPendientes,
                MensajeAlerta = hayPendientes ? "⚠️ ATENCIÓN: Hay pedidos en cocina. Confirme antes de cobrar." : null,



                Pedidos = pedidosQuery.Select(p => new PedidoPorCobrarDTO
                {
                    IdPedido = p.IdPedido,
                    NombreCliente = p.nombreCliente,
                    TotalPedido = p.Monto,
                    Estado = p.EstadoPedido,
                    FechaRegistro = p.FechaRegistro,
                    EsAdicional = p.EsAdicional,
                    IdPedidoPadre = p.IdPedidoPadre,
                    Items = detallesQuery
                        .Where(d => d.dp.IdPedido == p.IdPedido)
                        .Select(d => new DetallePedidoDTO
                        {
                            IDDetallePedido = d.dp.IdDetallePedido,
                            IDPedido = d.dp.IdPedido,
                            Cantidad = d.dp.Cantidad,
                            Subtotal = d.dp.Subtotal,
                            Comentario = d.dp.Comentario,
                            IDPlato = d.dp.IdPlato,
                            Plato = d.NombrePlato,
                            Precio = d.PrecioPlato,
                            TipoPapas = d.dp.TipoPapas,
                            IdSabor = d.dp.IdSabor,
                            Sabor = null,
                            DetallePedidoAdicional = adicionalesQuery
                                .Where(a => a.da.IdDetallePedido == d.dp.IdDetallePedido)
                                .Select(a => new DetallePedidoAdicionalDTO
                                {
                                    Cantidad = a.da.Cantidad,
                                    Precio = a.PrecioAdicional,
                                    Adicional = a.NombreAdicional

                                }).ToList()

                        }).ToList()
                }).ToList()
            };

            foreach (var pedido in resumen.Pedidos)
            {
                foreach (var item in pedido.Items)
                {
                    if (item.IdSabor.HasValue &&
                        diccionarioSabores.TryGetValue(item.IdSabor.Value, out string nombreSabor))
                    {
                        item.Sabor = nombreSabor;
                    }
                }
            }

            return resumen;
        }



        public async Task<List<DetalleAdicionalPlatoDTO>> GetAdicionalesByPlato(int idPlato)
        {
            try
            {
                return await (from dpa in _context.DETALLEPLATOADICIONAL
                              join a in _context.ADICIONAL on dpa.IdAdicional equals a.IdAdicional
                              where dpa.IdPlato == idPlato && a.Estado == true
                              select new DetalleAdicionalPlatoDTO
                              {
                                  IDDetalle = dpa.IdDetalle,
                                  IDPlato = dpa.IdPlato,
                                  IDAdicional = dpa.IdAdicional,
                                  Precio = a.Precio,
                                  Nombre = a.Nombre
                              }).ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener adicionales por plato: {ex}");
                return new List<DetalleAdicionalPlatoDTO>();
            }
        }
        public async Task<ResponseCommonDTO> AddDetallePedidoAdicional(DetallePedidoAdicionalDTO detalleAdicional)
        {
            try
            {
                // Obtener el detalle padre para conocer el ID del plato
                var detallePadre = await _context.DETALLEPEDIDO
                    .FirstOrDefaultAsync(dp => dp.IdDetallePedido == detalleAdicional.IDDetallePedido);

                if (detallePadre == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El detalle de pedido no existe" };
                }

                // Obtener el plato directamente por ID para verificar la relación
                var plato = await _context.PLATO.FindAsync(detallePadre.IdPlato);
                if (plato == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El plato asociado no existe" };
                }

                // Verificar si el adicional está permitido para este plato
                var relacionValida = await _context.DETALLEPLATOADICIONAL
                    .AnyAsync(dpa => dpa.IdPlato == detallePadre.IdPlato &&
                                   dpa.IdAdicional == detalleAdicional.IDAdicional);

                if (!relacionValida)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Este adicional no está permitido para el plato seleccionado"
                    };
                }

                var adicional = await _context.ADICIONAL.FindAsync(detalleAdicional.IDAdicional);
                if (adicional == null || !adicional.Estado)
                {
                    return new ResponseCommonDTO { success = false, message = "El adicional no existe o no está disponible" };
                }

                if (adicional.Precio <= 0)
                {
                    return new ResponseCommonDTO { success = false, message = "El precio del adicional debe ser mayor a cero" };
                }

                var nuevoAdicional = new DetallePedidoAdicional
                {
                    IdDetallePedido = detalleAdicional.IDDetallePedido,
                    IdAdicional = detalleAdicional.IDAdicional,
                    Cantidad = detalleAdicional.Cantidad
                };

                _context.DETALLEPEDIDOADICIONAL.Add(nuevoAdicional);
                await _context.SaveChangesAsync();

                // Actualizar subtotal del detalle padre
                detallePadre.Subtotal += adicional.Precio * detalleAdicional.Cantidad;
                await _context.SaveChangesAsync();

                // Actualizar monto total del pedido
                await ActualizarMontoPedido(detallePadre.IdPedido);

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Adicional agregado correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }
        public async Task<ResponseCommonDTO> RemoveDetallePedidoAdicional(int idDetalleAdicional)
        {
            try
            {
                var detalleAdicional = await _context.DETALLEPEDIDOADICIONAL
                    .FirstOrDefaultAsync(da => da.IdDetallePedidoAdicional == idDetalleAdicional);

                if (detalleAdicional == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El adicional no existe" };
                }

                var detallePadre = await _context.DETALLEPEDIDO.FindAsync(detalleAdicional.IdDetallePedido);
                if (detallePadre == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El detalle padre no existe" };
                }

                var adicional = await _context.ADICIONAL.FindAsync(detalleAdicional.IdAdicional);
                if (adicional != null)
                {
                    detallePadre.Subtotal -= adicional.Precio * detalleAdicional.Cantidad;
                }

                _context.DETALLEPEDIDOADICIONAL.Remove(detalleAdicional);
                await _context.SaveChangesAsync();

                await ActualizarMontoPedido(detallePadre.IdPedido);

                return new ResponseCommonDTO { success = true, message = "Adicional eliminado correctamente" };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }

        public async Task<ResponseCommonDTO> UpdateDetallePedidoAdicional(DetallePedidoAdicionalDTO detalleAdicional)
        {
            try
            {
                var detalleExistente = await _context.DETALLEPEDIDOADICIONAL
                    .FirstOrDefaultAsync(da => da.IdDetallePedidoAdicional == detalleAdicional.IDDetallePedidoAdicional);

                if (detalleExistente == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El adicional no existe" };
                }

                var detallePadre = await _context.DETALLEPEDIDO.FindAsync(detalleExistente.IdDetallePedido);
                if (detallePadre == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El detalle padre no existe" };
                }

                var adicional = await _context.ADICIONAL.FindAsync(detalleAdicional.IDAdicional);
                if (adicional == null || !adicional.Estado)
                {
                    return new ResponseCommonDTO { success = false, message = "El adicional no existe o no está disponible" };
                }

                if (adicional.Precio <= 0)
                {
                    return new ResponseCommonDTO { success = false, message = "El precio del adicional debe ser mayor a cero" };
                }

                var adicionalAnterior = await _context.ADICIONAL.FindAsync(detalleExistente.IdAdicional);
                decimal precioAnterior = adicionalAnterior?.Precio ?? 0;

                var diferenciaSubtotal = (adicional.Precio * detalleAdicional.Cantidad) -
                                      (precioAnterior * detalleExistente.Cantidad);

                detalleExistente.IdAdicional = detalleAdicional.IDAdicional;
                detalleExistente.Cantidad = detalleAdicional.Cantidad;

                detallePadre.Subtotal += diferenciaSubtotal;

                await _context.SaveChangesAsync();

                await ActualizarMontoPedido(detallePadre.IdPedido);

                return new ResponseCommonDTO { success = true, message = "Adicional actualizado correctamente" };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }

        public async Task<ResponseCommonDTO> ActualizarUltimaModificacion(int idPedido, DateTime ultimaModificacion)
        {
            try
            {
                var pedido = await _context.PEDIDO.FindAsync(idPedido);

                if (pedido == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El pedido no existe" };
                }

                pedido.UltModificacion = ultimaModificacion;
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Última modificación actualizada correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO
                {
                    success = false,
                    message = "Error al actualizar: " + ex.Message
                };
            }
        }

        private async Task ActualizarMontoPedido(int idPedido)
        {
            var pedido = await _context.PEDIDO.FindAsync(idPedido);
            if (pedido != null)
            {
                pedido.Monto = await _context.DETALLEPEDIDO
                    .Where(d => d.IdPedido == idPedido)
                    .SumAsync(d => d.Subtotal);

                await _context.SaveChangesAsync();
            }
        }

        // Métodos adicionales para manejo de Sabores
        public async Task<List<SaboresDTO>> GetSabores()
        {
            try
            {
                return await _context.SABORES
                    .Where(s => s.Estado == true)
                    .Join(_context.PLATO,
                        sabor => sabor.IdPlato,
                        plato => plato.IdPlato,
                        (sabor, plato) => new SaboresDTO
                        {
                            IDSabor = sabor.IdSabor,
                            Nombre = sabor.Nombre,
                            IDPlato = sabor.IdPlato,
                            Plato = plato.Nombre,
                            Estado = sabor.Estado
                        })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener sabores: {ex}");
                return new List<SaboresDTO>();
            }
        }

        public async Task<List<SaboresDTO>> GetSaboresByPlato(int idPlato)
        {
            try
            {
                return await _context.SABORES
                    .Where(s => s.Estado == true && s.IdPlato == idPlato)
                    .Join(_context.PLATO,
                        sabor => sabor.IdPlato,
                        plato => plato.IdPlato,
                        (sabor, plato) => new SaboresDTO
                        {
                            IDSabor = sabor.IdSabor,
                            Nombre = sabor.Nombre,
                            IDPlato = sabor.IdPlato,
                            Plato = plato.Nombre,
                            Estado = sabor.Estado
                        })
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener sabores por categoría: {ex}");
                return new List<SaboresDTO>();
            }
        }

        public async Task<List<string>> GetTiposPapasDisponibles()
        {
            // Puedes obtener esto de una tabla en la base de datos si es dinámico
            return await Task.FromResult(new List<string>
            {
                "Papa Frita",
                "Papa al Hilo"
            });
        }
        public async Task<ResponseCommonDTO> PatchCancelarPedido(int idPedido, string nuevoEstado, int idUsuarioInt, string ipOrigen)
        {
            if (nuevoEstado != "CANCELADO")
            {
                return new ResponseCommonDTO { success = false, message = "Operación no válida para este endpoint." };
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                try
                {
                    // 1. Obtener pedido (sin lazy loading/virtuals, carga directa)
                    var pedido = await _context.PEDIDO.FindAsync(idPedido);
                    if (pedido == null) return new ResponseCommonDTO { success = false, message = "Pedido no encontrado." };

                    if (pedido.EstadoPedido == "CANCELADO")
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO { success = false, message = "El pedido ya está cancelado." };
                    }

                    // 2. Restaurar Stock (Lógica de platos)
                    var detallesEntidad = await _context.DETALLEPEDIDO
                        .Where(d => d.IdPedido == idPedido)
                        .ToListAsync();

                    foreach (var detalle in detallesEntidad)
                    {
                        var plato = await _context.PLATO.FindAsync(detalle.IdPlato);
                        if (plato != null)
                        {
                            plato.Stock += detalle.Cantidad;
                            _context.PLATO.Update(plato);
                        }
                    }

                    // 3. Lógica de Delivery vs Mesa
                    if (pedido.IsDelivery == true)
                    {
                        var enlaceVenta = await _context.DETALLEVENTAPEDIDO.FirstOrDefaultAsync(dv => dv.IdPedido == idPedido);
                        if (enlaceVenta != null)
                        {
                            var venta = await _context.VENTA.FindAsync(enlaceVenta.IdVenta);
                            if (venta != null && venta.Estado == true)
                            {
                                venta.Estado = false; // Anulamos la venta de delivery
                                venta.FechaAbonado = DateTime.Now;
                                _context.VENTA.Update(venta);
                            }
                        }
                    }
                    else if (pedido.IdMesa.HasValue)
                    {

                        bool todaviaHayActividad = await _context.PEDIDO
                            .AnyAsync(p => p.IdMesa == pedido.IdMesa
                                           && p.IdPedido != idPedido
                                           && p.EstadoPedido != "CANCELADO"
                                           && p.EstadoPedido != "ABONADO");

                        var mesa = await _context.MESA.FindAsync(pedido.IdMesa.Value);
                        if (mesa != null)
                        {
                            if (!todaviaHayActividad)
                            {
                                mesa.Habilitado = true;
                                mesa.IdUsuario = null;
                                mesa.Total = 0;
                            }

                            _context.MESA.Update(mesa);
                        }
                    }

                    string estadoAnterior = pedido.EstadoPedido;
                    pedido.EstadoPedido = "CANCELADO";
                    pedido.Estado = true;
                    pedido.UltModificacion = DateTime.Now;

                   
                    _context.PEDIDO.Update(pedido);

                     var usuario = await _context.USUARIO.FindAsync(idUsuarioInt);
                    string nombreParaLog = usuario?.Nombre ?? "Desconocido";

                    var log = new AuditLog
                    {
                        UsuarioId = idUsuarioInt,
                        Accion = "CANCELAR",
                        Entidad = "PEDIDO",
                        EntidadId = idPedido,
                        DatosAnteriores = estadoAnterior,
                        IpOrigen = ipOrigen,
                        FechaHora = DateTime.Now, // O DateTime.UtcNow si manejas zonas horarias
                        UsuarioNombre = nombreParaLog
                    };

                    // Insertar el log en el mismo Contexto que está en la transacción
                    _context.AUDITLOG.Add(log);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    // 5. Mapeo de respuesta (DTO manual para evitar ciclos de navegación)
                    var detallesDto = detallesEntidad.Select(d => new DetallePedidoDTO
                    {
                        IDDetallePedido = d.IdDetallePedido,
                        IDPlato = d.IdPlato,
                        Cantidad = d.Cantidad,
                        Subtotal = d.Subtotal
                    }).ToList();

                    var pedidoDto = new PedidoDTO
                    {
                        IDPedido = pedido.IdPedido,
                        Estado = pedido.Estado,
                        EstadoPedido = pedido.EstadoPedido,
                        Monto = pedido.Monto,
                        FechaRegistro = pedido.FechaRegistro,
                        IDUsuario = pedido.IdUsuario,
                        IDMesa = pedido.IdMesa,
                        IsDelivery = pedido.IsDelivery,
                        nombreCliente = pedido.nombreCliente,
                        DetallePedido = detallesDto
                    };

                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Pedido cancelado. La mesa se mantuvo ocupada por seguridad.",
                        data = new { idUsuario = pedido.IdUsuario, isDelivery = pedido.IsDelivery, pedido = pedidoDto }
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = $"Error: {ex.Message}" };
                }
            });
        }
        public async Task<ResponseCommonDTO> PatchEstadoPedido(int idPedido, string nuevoEstado, int idUsuarioInt, string ipOrigen)
        {
            try
            {
                if (nuevoEstado == "CANCELADO")
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "Endpoint incorrecto. Para cancelar use el método PatchCancelarPedido."
                    };
                }

                var pedido = await _context.PEDIDO.FindAsync(idPedido);
                if (pedido == null)
                {
                    return new ResponseCommonDTO { success = false, message = "Pedido no encontrado" };
                }

                if (pedido.EstadoPedido == "ABONADO" || pedido.EstadoPedido == "CANCELADO")
                {
                    return new ResponseCommonDTO { success = false, message = $"El pedido ya está cerrado ({pedido.EstadoPedido})." };
                }

                if (pedido.IsDelivery == true)
                {
                    nuevoEstado = "ABONADO";
                }
                else
                {

                    if (nuevoEstado == "ABONADO")
                    {

                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = "ACCESO DENEGADO: No se puede marcar una mesa como ABONADA desde aquí. Realice el cobro en Caja."
                        };
                    }

                    var estadosMesaPermitidos = new List<string> { "ENVIADO", "ENTREGADO" };
                    if (!estadosMesaPermitidos.Contains(nuevoEstado))
                    {
                        return new ResponseCommonDTO { success = false, message = "Estado no válido para una mesa." };
                    }
                }

                string estadoAnterior = pedido.EstadoPedido;
                pedido.EstadoPedido = nuevoEstado;
                pedido.UltModificacion = DateTime.Now;

                var usuario = await _context.USUARIO.FindAsync(idUsuarioInt);
                string nombreParaLog = usuario?.Nombre ?? "Desconocido";
                _context.PEDIDO.Update(pedido);

                var log = new AuditLog
                {
                    UsuarioId = idUsuarioInt,
                    Accion = "CAMBIO A " + nuevoEstado,
                    Entidad = "PEDIDO",
                    EntidadId = idPedido,
                    DatosAnteriores = estadoAnterior,
                    IpOrigen = ipOrigen,
                    FechaHora = DateTime.Now, // O DateTime.UtcNow si manejas zonas horarias
                    UsuarioNombre = nombreParaLog
                };

                // Insertar el log en el mismo Contexto que está en la transacción
                _context.AUDITLOG.Add(log);

                await _context.SaveChangesAsync();

                var detalles = await _context.DETALLEPEDIDO
                    .Where(d => d.IdPedido == idPedido)
                    .Select(d => new DetallePedidoDTO
                    {
                        IDDetallePedido = d.IdDetallePedido,
                        IDPlato = d.IdPlato,
                        Cantidad = d.Cantidad,
                        Subtotal = d.Subtotal
                    }).ToListAsync();

                var pedidoDto = new PedidoDTO
                {
                    IDPedido = pedido.IdPedido,
                    Estado = pedido.Estado,
                    EstadoPedido = pedido.EstadoPedido,
                    Monto = pedido.Monto,
                    FechaRegistro = pedido.FechaRegistro,
                    IDUsuario = pedido.IdUsuario,
                    IDMesa = pedido.IdMesa,
                    IsDelivery = pedido.IsDelivery,
                    nombreCliente = pedido.nombreCliente,
                    DetallePedido = detalles
                };

                return new ResponseCommonDTO
                {
                    success = true,
                    message = $"Estado actualizado a: {nuevoEstado}",
                    data = new { idUsuario = pedido.IdUsuario, isDelivery = pedido.IsDelivery, pedido = pedidoDto }
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = ex.Message };
            }
        }


        public async Task<List<PedidoDTO>> GetPedidosByUsuario(int idUsuario)
        {
            try
            {
                // Consulta principal de pedidos filtrados por usuario
                var query = await (from p in _context.PEDIDO
                                   join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                                   from cliente in clientes.DefaultIfEmpty()
                                   join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                                   join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                                   from mesa in mesas.DefaultIfEmpty()
                                   where p.Estado == true && p.IdUsuario == idUsuario
                                   select new PedidoDTO
                                   {
                                       IDPedido = p.IdPedido,
                                       Estado = p.Estado,
                                       Monto = Convert.ToDecimal(p.Monto),
                                       FechaEliminado = p.FechaEliminado,
                                       FechaRegistro = p.FechaRegistro,
                                       UltModificacion = p.UltModificacion,
                                       nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                       EstadoPedido = p.EstadoPedido,
                                       IDUsuario = p.IdUsuario,
                                       IDCliente = p.IdCliente,
                                       IsDelivery = p.IsDelivery,
                                       Cliente = cliente != null ? cliente.Nombre : null,
                                       Usuario = u.Nombre,
                                       IDMesa = p.IdMesa,
                                       Mesa = mesa != null ? mesa.Nombre : null,
                                       IdPedidoPadre = p.IdPedidoPadre,
                                       EsAdicional = p.EsAdicional,
                                   })
                           .ToListAsync();


                var pedidoIds = query.Select(p => p.IDPedido).ToList();

                // Consulta de detalles de pedidos con información de sabor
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

                // Consulta de adicionales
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

                // Organizar y asignar detalles y adicionales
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
                        }
                    }
                }

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetPedidosByUsuario: {ex}");
                return new List<PedidoDTO>();
            }
        }


        public async Task<ResponseCommonDTO> UpdatePedidoCompleto(PedidoDTO pItem)
        {
            var executionStrategy = _context.Database.CreateExecutionStrategy();
            return await executionStrategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync(
    System.Data.IsolationLevel.Serializable  // 👈 esto es clave
);
                try
                {

                    var pedidoOriginal = await _context.PEDIDO
                        .FirstOrDefaultAsync(p => p.IdPedido == pItem.IDPedido);

                    if (pedidoOriginal == null)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = "El pedido no existe"
                        };
                    }

                    var usuario = await _context.USUARIO.FindAsync(pItem.IDUsuario);
                    if (usuario == null)
                    {
                        await transaction.RollbackAsync();
                        return new ResponseCommonDTO
                        {
                            success = false,
                            message = "El usuario no existe"
                        };
                    }
 // ============================================================
            // NUEVA LÓGICA: GESTIÓN DE CAMBIO DE MESA
            // ============================================================
            
            // Verificar si hubo cambio de mesa
            int? idMesaOriginal = pedidoOriginal.IdMesa;
            int? idMesaNueva = pItem.IDMesa;
            
            // Si NO es delivery y hubo cambio de mesa (o se asignó mesa nueva)
            if (!pItem.IsDelivery && idMesaNueva.HasValue)
            {
                // CASO 1: El pedido NO tenía mesa antes y AHORA tiene mesa
                if (!idMesaOriginal.HasValue && idMesaNueva.HasValue)
                {
                    // Ocupar la nueva mesa
                    await OcuparMesa(idMesaNueva.Value, pItem.IDUsuario);
                }
                // CASO 2: El pedido CAMBIÓ de mesa (tenía una mesa y ahora tiene otra diferente)
                else if (idMesaOriginal.HasValue && idMesaNueva.HasValue && idMesaOriginal.Value != idMesaNueva.Value)
                {
                    // Liberar la mesa anterior SOLO si no tiene otros pedidos activos
                    await LiberarMesaSiNoTienePedidos(idMesaOriginal.Value, idPedidoExcluir: pItem.IDPedido);
                    
                    // Ocupar la nueva mesa
                    await OcuparMesa(idMesaNueva.Value, pItem.IDUsuario);
                }
            }
            // CASO 3: El pedido tenía mesa y AHORA es delivery o no tiene mesa (se libera)
            else if (!pItem.IsDelivery && idMesaOriginal.HasValue && !idMesaNueva.HasValue)
            {
                await LiberarMesaSiNoTienePedidos(idMesaOriginal.Value, idPedidoExcluir: pItem.IDPedido);
            }
            // CASO 4: Era delivery y ahora tiene mesa
            else if (pItem.IsDelivery == false && idMesaNueva.HasValue && pedidoOriginal.IsDelivery == true)
            {
                await OcuparMesa(idMesaNueva.Value, pItem.IDUsuario);
            }

            // ============================================================
            // FIN DE LA NUEVA LÓGICA
            // ============================================================

                    var detallesOriginales = await _context.DETALLEPEDIDO
                        .Where(d => d.IdPedido == pItem.IDPedido)
                        .ToListAsync();

                    foreach (var det in detallesOriginales)
                    {
                        Console.WriteLine($"  IdPlato: {det.IdPlato}, Cantidad: {det.Cantidad}");
                    }


                    var stockPedidoOriginal = detallesOriginales
                        .GroupBy(d => d.IdPlato)
                        .ToDictionary(g => g.Key, g => g.Sum(d => d.Cantidad));

                    Console.WriteLine("\n--- CANTIDADES AGRUPADAS DEL PEDIDO ORIGINAL ---");
                    foreach (var kvp in stockPedidoOriginal)
                    {
                        Console.WriteLine($"  IdPlato: {kvp.Key}, Cantidad Total Original: {kvp.Value}");
                    }

                    var stockPedidoNuevo = pItem.DetallePedido != null && pItem.DetallePedido.Any()
                        ? pItem.DetallePedido
                            .GroupBy(d => d.IDPlato)
                            .ToDictionary(g => g.Key, g => g.Sum(d => d.Cantidad))
                        : new Dictionary<int, int>();


                    if (pItem.DetallePedido != null)
                    {
                        foreach (var det in pItem.DetallePedido)
                        {
                            Console.WriteLine($"  IdPlato: {det.IDPlato}, Cantidad: {det.Cantidad}");
                        }
                    }


                    foreach (var kvp in stockPedidoNuevo)
                    {
                        Console.WriteLine($"  IdPlato: {kvp.Key}, Cantidad Total Nueva: {kvp.Value}");
                    }


                    var diferenciasStock = new Dictionary<int, int>();

                    foreach (var kvp in stockPedidoNuevo)
                    {
                        int cantidadOriginal = stockPedidoOriginal.ContainsKey(kvp.Key)
                            ? stockPedidoOriginal[kvp.Key]
                            : 0;
                        int diferencia = kvp.Value - cantidadOriginal;
                        diferenciasStock[kvp.Key] = diferencia;

                        Console.WriteLine($"\n  Plato ID {kvp.Key}:");
                        Console.WriteLine($"    Cantidad Nueva: {kvp.Value}");
                        Console.WriteLine($"    Cantidad Original: {cantidadOriginal}");
                        Console.WriteLine($"    Diferencia (NUEVO - ORIGINAL): {diferencia}");
                    }

                    foreach (var kvp in stockPedidoOriginal)
                    {
                        if (!stockPedidoNuevo.ContainsKey(kvp.Key))
                        {
                            int diferencia = -kvp.Value;
                            diferenciasStock[kvp.Key] = diferencia;
                        }
                    }

                    foreach (var kvp in diferenciasStock)
                    {
                        string accion = kvp.Value > 0 ? "ADICIONALES REQUERIDOS" :
                                        kvp.Value < 0 ? "PLATOS A DEVOLVER" : "SIN CAMBIOS";
                        Console.WriteLine($"  IdPlato: {kvp.Key}, Diferencia: {kvp.Value} ({accion})");
                    }


                    foreach (var diferencia in diferenciasStock.Where(d => d.Value > 0))
                    {
                        int idPlato = diferencia.Key;
                        int cantidadAdicional = diferencia.Value;

                        var platoParaLog = await _context.PLATO.FindAsync(idPlato);
                        if (platoParaLog != null)
                        {
                            Console.WriteLine($"    Stock actual disponible: {platoParaLog.Stock}");
                            Console.WriteLine($"    ¿Stock suficiente? {(platoParaLog.Stock >= cantidadAdicional ? "SÍ ✓" : "NO ✗")}");
                        }

                        var stockResponse = await _platoRepository.verificarStock(idPlato, cantidadAdicional);

                        Console.WriteLine($"    Resultado verificación: {stockResponse.message}");

                        if (!stockResponse.success)
                        {
                            Console.WriteLine($"\n✗✗✗ ERROR: Stock insuficiente ✗✗✗");
                            Console.WriteLine($"    Mensaje: {stockResponse.message}");
                            await transaction.RollbackAsync();
                            return new ResponseCommonDTO
                            {
                                success = false,
                                message = $"{stockResponse.message}. Se necesitan {cantidadAdicional} adicionales."
                            };
                        }

                        Console.WriteLine($"    ✓ Stock verificado correctamente");
                    }


                    if (pItem.IDCliente.HasValue && pItem.IDCliente.Value != 0)
                    {
                        var cliente = await _context.CLIENTE.FindAsync(pItem.IDCliente.Value);
                        if (cliente == null)
                        {
                            await transaction.RollbackAsync();
                            return new ResponseCommonDTO
                            {
                                success = false,
                                message = "El cliente no existe"
                            };
                        }
                        pItem.Cliente = $"{cliente.Nombre} {cliente.Apellido}";
                    }


                    Console.WriteLine("\n--- ELIMINANDO DETALLES ANTIGUOS ---");


                    var idsDetallesAntiguos = detallesOriginales.Select(d => d.IdDetallePedido).ToList();

                    Console.WriteLine($"  IDs de detalles a eliminar: {string.Join(", ", idsDetallesAntiguos)}");

                    var todosLosAdicionalesAntiguos = await _context.DETALLEPEDIDOADICIONAL
                        .Where(da => idsDetallesAntiguos.Contains(da.IdDetallePedido))
                        .ToListAsync();

                    if (todosLosAdicionalesAntiguos.Any())
                    {
                        Console.WriteLine($"  Eliminando {todosLosAdicionalesAntiguos.Count} adicionales");
                        _context.DETALLEPEDIDOADICIONAL.RemoveRange(todosLosAdicionalesAntiguos);


                        await _context.SaveChangesAsync();
                        Console.WriteLine("  ✓ Adicionales eliminados y guardados");
                    }
                    else
                    {
                        Console.WriteLine("  No hay adicionales para eliminar");
                    }

                    // TERCERO: Ahora sí eliminar los detalles (ya no tienen referencias)
                    Console.WriteLine($"  Eliminando {detallesOriginales.Count} detalles del pedido");
                    _context.DETALLEPEDIDO.RemoveRange(detallesOriginales);


                    await _context.SaveChangesAsync();

                    pedidoOriginal.Estado = pItem.Estado;
                    pedidoOriginal.EstadoPedido = pItem.EstadoPedido;
                    pedidoOriginal.UltModificacion = DateTime.Now;
                    pedidoOriginal.nombreCliente = pItem.nombreCliente ?? "";
                    pedidoOriginal.IsDelivery = pItem.IsDelivery;
                    pedidoOriginal.IdUsuario = pItem.IDUsuario;
                    pedidoOriginal.IdCliente = pItem.IDCliente;
                    pedidoOriginal.IdMesa = pItem.IDMesa;
                    pedidoOriginal.IdPedidoPadre = pItem.IdPedidoPadre ?? pedidoOriginal.IdPedidoPadre;
                    pedidoOriginal.EsAdicional = pItem.EsAdicional; // (Req

                    decimal montoTotal = 0;


                    Console.WriteLine("\n--- CREANDO NUEVOS DETALLES DEL PEDIDO ---");
                    if (pItem.DetallePedido != null && pItem.DetallePedido.Any())
                    {
                        foreach (var detalleDto in pItem.DetallePedido)
                        {
                            // Buscar el plato
                            var plato = await _context.PLATO.FindAsync(detalleDto.IDPlato);
                            if (plato == null)
                            {
                                await transaction.RollbackAsync();
                                return new ResponseCommonDTO
                                {
                                    success = false,
                                    message = $"Plato con ID {detalleDto.IDPlato} no encontrado"
                                };
                            }

                            // Validación de sabor si existe
                            if (detalleDto.IdSabor.HasValue && detalleDto.IdSabor.Value != 0)
                            {
                                var sabor = await _context.SABORES.FindAsync(detalleDto.IdSabor.Value);
                                if (sabor == null)
                                {
                                    await transaction.RollbackAsync();
                                    return new ResponseCommonDTO
                                    {
                                        success = false,
                                        message = $"Sabor con ID {detalleDto.IdSabor} no encontrado"
                                    };
                                }
                            }

                            // Configuración de detalles del pedido
                            detalleDto.Precio = plato.Precio;
                            detalleDto.Plato = plato.Nombre;
                            detalleDto.Subtotal = plato.Precio * detalleDto.Cantidad;

                            Console.WriteLine($"  Creando detalle: {plato.Nombre} x{detalleDto.Cantidad} = ${detalleDto.Subtotal}");

                            var detalle = new DetallePedido
                            {
                                IdPedido = pedidoOriginal.IdPedido,
                                IdPlato = detalleDto.IDPlato,
                                Cantidad = detalleDto.Cantidad,
                                Subtotal = detalleDto.Subtotal,
                                Comentario = detalleDto.Comentario,
                                IdPromocion = detalleDto.IDPromocion,
                                IdSabor = detalleDto.IdSabor,
                                TipoPapas = detalleDto.TipoPapas
                            };

                            _context.DETALLEPEDIDO.Add(detalle);
                            await _context.SaveChangesAsync();

                            if (detalleDto.DetallePedidoAdicional != null && detalleDto.DetallePedidoAdicional.Any())
                            {
                                Console.WriteLine($"    Procesando {detalleDto.DetallePedidoAdicional.Count} adicionales");
                                foreach (var adicionalDto in detalleDto.DetallePedidoAdicional)
                                {
                                    var adicional = await _context.ADICIONAL.FindAsync(adicionalDto.IDAdicional);
                                    if (adicional == null)
                                    {
                                        await transaction.RollbackAsync();
                                        return new ResponseCommonDTO
                                        {
                                            success = false,
                                            message = $"Adicional con ID {adicionalDto.IDAdicional} no encontrado"
                                        };
                                    }

                                    adicionalDto.Precio = adicional.Precio;
                                    adicionalDto.Adicional = adicional.Nombre;

                                    // Actualizar subtotal del detalle con el costo del adicional
                                    decimal costoAdicional = adicional.Precio * adicionalDto.Cantidad * detalleDto.Cantidad;
                                    detalle.Subtotal += costoAdicional;

                                    Console.WriteLine($"      + {adicional.Nombre} x{adicionalDto.Cantidad} = ${costoAdicional}");

                                    var detalleAdicional = new DetallePedidoAdicional
                                    {
                                        IdDetallePedido = detalle.IdDetallePedido,
                                        IdAdicional = adicionalDto.IDAdicional,
                                        Cantidad = adicionalDto.Cantidad
                                    };

                                    _context.DETALLEPEDIDOADICIONAL.Add(detalleAdicional);
                                }

                                await _context.SaveChangesAsync();

                                // Actualizar el detalle con el subtotal correcto incluyendo adicionales
                                _context.DETALLEPEDIDO.Update(detalle);
                                await _context.SaveChangesAsync();
                            }

                            // Acumular el monto total
                            montoTotal += detalle.Subtotal;
                            Console.WriteLine($"    Subtotal del detalle (con adicionales): ${detalle.Subtotal}");
                        }
                    }

                    Console.WriteLine($"\n  MONTO TOTAL CALCULADO: ${montoTotal}");



                    foreach (var diferencia in diferenciasStock)
                    {
                        int idPlato = diferencia.Key;
                        int diferenciaCantidad = diferencia.Value;

                        var plato = await _context.PLATO.FindAsync(idPlato);
                        if (plato != null)
                        {
                            int stockAnterior = plato.Stock;

                            if (diferenciaCantidad > 0)
                            {

                                plato.Stock -= diferenciaCantidad;

                            }
                            else if (diferenciaCantidad < 0)
                            {

                                int cantidadDevuelta = Math.Abs(diferenciaCantidad);
                                plato.Stock += cantidadDevuelta;

                            }
                            else
                            {
                                Console.WriteLine($"  Plato '{plato.Nombre}' (ID: {idPlato}): Sin cambios (diferencia = 0)");
                            }

                            _context.PLATO.Update(plato);
                        }
                    }

                    pedidoOriginal.Monto = montoTotal;
                    _context.PEDIDO.Update(pedidoOriginal);

                    await _context.SaveChangesAsync();


                    pItem.Usuario = $"{usuario.Nombre} {usuario.Apellido}";
                    pItem.Monto = montoTotal;

                    await transaction.CommitAsync();


                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Pedido actualizado correctamente",
                        data = new
                        {
                            usuario = pItem.Usuario,
                            monto = montoTotal,
                            idUsuarioPropietario = pedidoOriginal.IdUsuario, // Agregamos esto para el mozo
                            isDelivery = pedidoOriginal.IsDelivery,
                            pedido = pItem // El DTO actualizado con sus detalles
                        }
                    };
                }
                catch (DbUpdateException dbEx)
                {
                    await transaction.RollbackAsync();

                    var innerException = dbEx.InnerException?.Message ?? dbEx.Message;
                    var stackTrace = dbEx.InnerException?.StackTrace ?? dbEx.StackTrace;

                    Console.WriteLine($"\n✗✗✗ ERROR DE BASE DE DATOS ✗✗✗");
                    Console.WriteLine($"Mensaje: {innerException}");
                    Console.WriteLine($"Stack Trace: {stackTrace}");

                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Error de base de datos: {innerException}"
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    Console.WriteLine($"\n✗✗✗ ERROR EN LA TRANSACCIÓN ✗✗✗");
                    Console.WriteLine($"Mensaje: {ex.Message}");
                    Console.WriteLine($"Inner Exception: {ex.InnerException?.Message}");
                    Console.WriteLine($"Stack Trace: {ex.StackTrace}");

                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Error al actualizar el pedido: {ex.Message}"
                    };
                }
            });
        }

private async Task OcuparMesa(int idMesa, int idUsuario)
{
    // UPDLOCK: bloquea la fila para que nadie más pueda leerla con intención de update
    // ROWLOCK: solo bloquea esa fila, no toda la tabla
    var mesa = await _context.MESA
        .FromSqlRaw("SELECT * FROM MESA WITH (UPDLOCK, ROWLOCK) WHERE IdMesa = {0}", idMesa)
        .FirstOrDefaultAsync();

    if (mesa != null)
    {
        // Doble verificación DENTRO del lock
        if (!mesa.Habilitado)
        {
            throw new InvalidOperationException($"La mesa {idMesa} ya está ocupada.");
        }

        mesa.Habilitado = false;
        mesa.IdUsuario = idUsuario;
        mesa.Total = 0;
        _context.MESA.Update(mesa);
        await _context.SaveChangesAsync();
    }
}

private async Task LiberarMesaSiNoTienePedidos(int idMesa, int idPedidoExcluir)
{
    // También con UPDLOCK para evitar que alguien ocupe mientras liberamos
    var mesa = await _context.MESA
        .FromSqlRaw("SELECT * FROM MESA WITH (UPDLOCK, ROWLOCK) WHERE IdMesa = {0}", idMesa)
        .FirstOrDefaultAsync();

    if (mesa == null) return;

    var tieneOtrosPedidos = await _context.PEDIDO
        .AnyAsync(p => p.IdMesa == idMesa
                      && p.IdPedido != idPedidoExcluir
                      && p.Estado == true
                      && p.EstadoPedido != "CANCELADO"
                      && p.EstadoPedido != "ABONADO");

    if (!tieneOtrosPedidos)
    {
        mesa.Habilitado = true;
        mesa.IdUsuario = null;
        mesa.Total = 0;
        _context.MESA.Update(mesa);
        await _context.SaveChangesAsync();
    }
}
        public async Task<(List<PedidoDTO> data, int totalCount)> GetPedidosCrepesEnCajaActual(
            int pageNumber, int pageSize, string search, string estado, string orderBy)
        {

            var (pedidos, total) = await GetPedidosPorCategoriaPaginados("CREPES", pageNumber, pageSize, search, estado, orderBy);

            return (pedidos, total);
        }



        public async Task<(List<PedidoDTO> data, int totalCount)> GetPedidosPizzaEnCajaActual(
            int pageNumber, int pageSize, string search, string estado, string orderBy)
        {

            var (pedidos, total) = await GetPedidosPorCategoriaPaginados("PIZZA Y HELADO", pageNumber, pageSize, search, estado, orderBy);

            return (pedidos, total);
        }

        public async Task<List<PedidoDTO>> GetListCocina(string pSearch = "")
        {
            try
            {
                // Obtener caja abierta
                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null)
                {
                    return new List<PedidoDTO>();
                }

                // Consulta base - SOLO pedidos ENVIADOS
                var query = from p in _context.PEDIDO
                            join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                            from cliente in clientes.DefaultIfEmpty()
                            join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                            join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                            from mesa in mesas.DefaultIfEmpty()
                            where p.Estado == true
                                  && p.FechaRegistro >= cajaAbierta.FechaInicio
                                  && p.EstadoPedido == "ENVIADO"  // ← Este es el filtro clave
                            select new PedidoDTO
                            {
                                IDPedido = p.IdPedido,
                                Estado = p.Estado,
                                Monto = Convert.ToDecimal(p.Monto),
                                FechaEliminado = p.FechaEliminado,
                                FechaRegistro = p.FechaRegistro,
                                UltModificacion = p.UltModificacion,
                                nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                EstadoPedido = p.EstadoPedido,
                                IDUsuario = p.IdUsuario,
                                IDCliente = p.IdCliente,
                                Cliente = cliente != null ? cliente.Nombre : null,
                                Usuario = u.Nombre,
                                IDMesa = p.IdMesa,
                                IsDelivery = p.IsDelivery,
                                Mesa = mesa != null ? mesa.Nombre : null
                            };

                // Aplicar búsqueda si se proporciona
                if (!string.IsNullOrWhiteSpace(pSearch))
                {
                    query = query.Where(p =>
                        (p.nombreCliente != null && p.nombreCliente.Contains(pSearch)) ||
                        (p.Cliente != null && p.Cliente.Contains(pSearch)) ||
                        (p.Usuario != null && p.Usuario.Contains(pSearch)) ||
                        (p.Mesa != null && p.Mesa.Contains(pSearch)) ||
                        p.IDPedido.ToString().Contains(pSearch));
                }

                // Ordenar y ejecutar consulta
                query = query.OrderByDescending(p => p.FechaRegistro);

                var pedidos = await query.ToListAsync();

                // 🔥 AQUÍ FALTA CARGAR LOS DETALLES - AGREGAR ESTO:
                await CargarDetallesAdicionales(pedidos);

                return pedidos;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetListCocina: {ex}");
                return new List<PedidoDTO>();
            }
        }
        public async Task<(List<PedidoDTO> Pedidos, int TotalCount)> GetPedidosByCajaActual(
            int? idUsuario,
            string rolUsuario,
            int pageNumber,
            int pageSize,
            string pSearch,
            string estado,
            string orderBy)
        {
            try
            {
                // Normalización de filtros
                pSearch = pSearch?.Trim();
                estado = estado?.Trim().ToUpper();

                // Obtener caja abierta
                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null)
                {
                    return (new List<PedidoDTO>(), 0);
                }

                // Consulta base
                var query = from p in _context.PEDIDO
                            join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                            from cliente in clientes.DefaultIfEmpty()
                            join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                            join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                            from mesa in mesas.DefaultIfEmpty()
                            where p.Estado == true
                                  && p.FechaRegistro >= cajaAbierta.FechaInicio
                            select new PedidoDTO
                            {
                                IDPedido = p.IdPedido,
                                Estado = p.Estado,
                                Monto = Convert.ToDecimal(p.Monto),
                                FechaEliminado = p.FechaEliminado,
                                FechaRegistro = p.FechaRegistro,
                                UltModificacion = p.UltModificacion,
                                nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                EstadoPedido = p.EstadoPedido,
                                IDUsuario = p.IdUsuario,
                                IDCliente = p.IdCliente,
                                Cliente = cliente != null ? cliente.Nombre : null,
                                Usuario = u.Nombre,
                                IDMesa = p.IdMesa,
                                IsDelivery = p.IsDelivery,
                                Mesa = mesa != null ? mesa.Nombre : null
                            };

                // Filtro por rol (mesero)
                if (rolUsuario == "MESERO" && idUsuario.HasValue)
                {
                    query = query.Where(p => p.IDUsuario == idUsuario.Value);
                }

                // Filtro por estado del pedido
                if (!string.IsNullOrEmpty(estado))
                {
                    query = query.Where(p =>
                        p.EstadoPedido != null &&
                        p.EstadoPedido.ToUpper() == estado);
                }

                // Búsqueda libre
                // Búsqueda libre
                if (!string.IsNullOrEmpty(pSearch))
                {
                    query = query.Where(x =>
                        x.IDPedido.ToString().Contains(pSearch) || // <--- AGREGA ESTA LÍNEA
                        (x.nombreCliente != null && x.nombreCliente.Contains(pSearch)) ||
                        (x.Cliente != null && x.Cliente.Contains(pSearch)) ||
                        (x.Mesa != null && x.Mesa.Contains(pSearch)) ||
                        (x.EstadoPedido != null && x.EstadoPedido.Contains(pSearch)) ||
                        (x.Usuario != null && x.Usuario.Contains(pSearch)) // Ojo: agregué x.Usuario != null por seguridad
                    );
                }

                // Total antes de paginar
                var totalCount = await query.CountAsync();

                // 🔥 ORDENAMIENTO (AQUÍ VA LA MAGIA)
                if (!string.IsNullOrEmpty(orderBy))
                {
                    switch (orderBy.ToLower())
                    {
                        case "updated":
                            query = query.OrderByDescending(p => p.UltModificacion);
                            break;

                        case "amount_asc":
                            query = query.OrderBy(p => p.Monto);
                            break;

                        case "amount_desc":
                            query = query.OrderByDescending(p => p.Monto);
                            break;

                        default:
                            query = query.OrderByDescending(p => p.FechaRegistro);
                            break;
                    }
                }
                else
                {
                    // DEFAULT → más reciente creado
                    query = query.OrderByDescending(p => p.FechaRegistro);
                }

                // Paginación
                var pedidos = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                await CargarDetallesAdicionales(pedidos);

                return (pedidos, totalCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetPedidosByCajaActual: {ex}");
                return (new List<PedidoDTO>(), 0);
            }
        }





        public async Task<(List<PedidoDTO> Pedidos, int TotalCount)> GetPedidosByCajaActualDeliverys(
            int? idUsuario,
            string rolUsuario,
            int pageNumber,
            int pageSize,
            string pSearch,
            string estado,
            string orderBy)
        {
            try
            {
                // Normalización de filtros
                pSearch = pSearch?.Trim();
                estado = estado?.Trim().ToUpper();

                // Obtener caja abierta
                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null)
                {
                    return (new List<PedidoDTO>(), 0);
                }

                // Consulta base
                var query = from p in _context.PEDIDO
                            join c in _context.CLIENTE on p.IdCliente equals c.IdCliente into clientes
                            from cliente in clientes.DefaultIfEmpty()
                            join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                            join m in _context.MESA on p.IdMesa equals m.IdMesa into mesas
                            from mesa in mesas.DefaultIfEmpty()
                            where p.Estado == true
                                  && p.FechaRegistro >= cajaAbierta.FechaInicio && p.IsDelivery == true
                            select new PedidoDTO
                            {
                                IDPedido = p.IdPedido,
                                Estado = p.Estado,
                                Monto = Convert.ToDecimal(p.Monto),
                                FechaEliminado = p.FechaEliminado,
                                FechaRegistro = p.FechaRegistro,
                                UltModificacion = p.UltModificacion,
                                nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                                EstadoPedido = p.EstadoPedido,
                                IDUsuario = p.IdUsuario,
                                IDCliente = p.IdCliente,
                                Cliente = cliente != null ? cliente.Nombre : null,
                                Usuario = u.Nombre,
                                IDMesa = p.IdMesa,
                                IsDelivery = p.IsDelivery,
                                Mesa = mesa != null ? mesa.Nombre : null
                            };

                // Filtro por rol (mesero)
                if (rolUsuario == "MESERO" && idUsuario.HasValue)
                {
                    query = query.Where(p => p.IDUsuario == idUsuario.Value);
                }

                // Filtro por estado del pedido
                if (!string.IsNullOrEmpty(estado))
                {
                    query = query.Where(p =>
                        p.EstadoPedido != null &&
                        p.EstadoPedido.ToUpper() == estado);
                }

                // Búsqueda libre

                if (!string.IsNullOrEmpty(pSearch))
                {
                    query = query.Where(x =>
                        x.IDPedido.ToString().Contains(pSearch) || // <--- AGREGA ESTA LÍNEA
                        (x.nombreCliente != null && x.nombreCliente.Contains(pSearch)) ||
                        (x.Cliente != null && x.Cliente.Contains(pSearch)) ||
                        (x.Mesa != null && x.Mesa.Contains(pSearch)) ||
                        (x.EstadoPedido != null && x.EstadoPedido.Contains(pSearch)) ||
                        (x.Usuario != null && x.Usuario.Contains(pSearch)) // Ojo: agregué x.Usuario != null por seguridad
                    );
                }

                // Total antes de paginar
                var totalCount = await query.CountAsync();

                // 🔥 ORDENAMIENTO (AQUÍ VA LA MAGIA)
                if (!string.IsNullOrEmpty(orderBy))
                {
                    switch (orderBy.ToLower())
                    {
                        case "updated":
                            query = query.OrderByDescending(p => p.UltModificacion);
                            break;

                        case "amount_asc":
                            query = query.OrderBy(p => p.Monto);
                            break;

                        case "amount_desc":
                            query = query.OrderByDescending(p => p.Monto);
                            break;

                        default:
                            query = query.OrderByDescending(p => p.FechaRegistro);
                            break;
                    }
                }
                else
                {
                    // DEFAULT → más reciente creado
                    query = query.OrderByDescending(p => p.FechaRegistro);
                }

                // Paginación
                var pedidos = await query
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                await CargarDetallesAdicionales(pedidos);

                return (pedidos, totalCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en PedidoRepository.GetPedidosByCajaActual: {ex}");
                return (new List<PedidoDTO>(), 0);
            }
        }






        private async Task CargarDetallesAdicionales(List<PedidoDTO> pedidos)
        {
            if (pedidos == null || !pedidos.Any())
                return;

            var pedidoIds = pedidos.Select(p => p.IDPedido).ToList();

            // Consulta de detalles de pedidos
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

            // Consulta de adicionales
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
        }

        public async Task<int> ObtenerUltimoPedidoIdAsync()
        {
            try
            {
                return await _context.PEDIDO
                    .OrderByDescending(p => p.IdPedido)
                    .Select(p => p.IdPedido)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ObtenerUltimoPedidoIdAsync: {ex}");
                return 0;
            }
        }
        public async Task<(List<PedidoDTO> data, int totalCount)> GetPedidosPostresEnCajaActual(
    int pageNumber, int pageSize, string search, string estado, string orderBy)
        {

            var (pedidos, total) = await GetPedidosPorCategoriaPaginados("POSTRES", pageNumber, pageSize, search, estado, orderBy);

            return (pedidos, total);
        }

        public async Task<(List<PedidoDTO> pedidos, int totalCount)> GetPedidosCoctelesEnCajaActual(int page, int size, string search, string estado, string order)
        {
            return await GetPedidosPorCategoriaPaginados("COCTELES", page, size, search, estado, order);
        }
        public async Task<bool> PedidoContieneCategoriaAsync(PedidoDTO pedido, string categoria)
        {
            try
            {

                if (pedido == null || string.IsNullOrWhiteSpace(categoria))
                    return false;

                if (pedido.DetallePedido == null || !pedido.DetallePedido.Any())
                {
                    Console.WriteLine($"⚠️ [CATEGORIA-CHECK] El pedido no tiene detalles cargados en el DTO.");
                    return false;
                }

                var categoriaUpper = categoria.ToUpper();


                var idCategoria = await _context.CATEGORIAPLATO
                    .Where(c => c.Nombre.ToUpper() == categoriaUpper)
                    .Select(c => c.IdCategoriaPlato)
                    .FirstOrDefaultAsync();

                if (idCategoria == 0)
                {
                    Console.WriteLine($"⚠️ [CATEGORIA-CHECK] No se encontró la categoría: {categoriaUpper}");
                    return false;
                }


                var idsPlatosEnPedido = pedido.DetallePedido.Select(d => d.IDPlato).ToList();

                Console.WriteLine($"🔍 [CATEGORIA-CHECK] Buscando '{categoriaUpper}' (ID: {idCategoria}) entre los {idsPlatosEnPedido.Count} platos del DTO.");


                var existe = await _context.PLATO
                    .AnyAsync(p => idsPlatosEnPedido.Contains(p.IdPlato)
                                   && p.IdCategoriaPlato == idCategoria
                                   && p.Estado == true);

                if (existe)
                {
                    Console.WriteLine($"✅ [CATEGORIA-CHECK] Se encontró '{categoriaUpper}' en el pedido.");
                }

                return existe;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ [ERROR-REPO] PedidoContieneCategoriaAsync: {ex.Message}");
                return false;
            }
        }
        private async Task<(List<PedidoDTO> pedidos, int totalCount)> GetPedidosPorCategoriaPaginados(
    string categoria, int pageNumber, int pageSize, string search, string estado, string orderBy)
        {
            try
            {

                var cajaAbierta = await _context.CAJA
                    .Where(c => c.FechaCierre == null)
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync();

                if (cajaAbierta == null) return (new List<PedidoDTO>(), 0);

                // 2. Obtener el ID de la categoría (como hacías antes)
                var idCategoria = await _context.CATEGORIAPLATO
                    .Where(c => c.Nombre.ToUpper() == categoria.ToUpper())
                    .Select(c => c.IdCategoriaPlato)
                    .FirstOrDefaultAsync();

                if (idCategoria == 0) return (new List<PedidoDTO>(), 0);


                var queryBase = from p in _context.PEDIDO
                                join dp in _context.DETALLEPEDIDO on p.IdPedido equals dp.IdPedido
                                join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                where p.Estado == true &&
                                      p.FechaRegistro >= cajaAbierta.FechaInicio &&
                                      pl.IdCategoriaPlato == idCategoria
                                select p;

                var queryFiltrada = queryBase.Distinct();


                if (!string.IsNullOrEmpty(search))
                {
                    queryFiltrada = queryFiltrada.Where(p => p.nombreCliente.Contains(search) || p.IdPedido.ToString().Contains(search));
                }

                if (!string.IsNullOrEmpty(estado))
                {
                    queryFiltrada = queryFiltrada.Where(p => p.EstadoPedido == estado);
                }


                int totalCount = await queryFiltrada.CountAsync();

                // 6. PAGINACIÓN
                var pedidosPaginados = await queryFiltrada
                    .OrderByDescending(p => p.FechaRegistro)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();


                var resultado = new List<PedidoDTO>();

                foreach (var p in pedidosPaginados)
                {

                    var cliente = await _context.CLIENTE.FirstOrDefaultAsync(c => c.IdCliente == p.IdCliente);
                    var usuario = await _context.USUARIO.FirstOrDefaultAsync(u => u.IdUsuario == p.IdUsuario);
                    var mesa = await _context.MESA.FirstOrDefaultAsync(m => m.IdMesa == p.IdMesa);

                    var dto = new PedidoDTO
                    {
                        IDPedido = p.IdPedido,
                        Monto = Convert.ToDecimal(p.Monto),
                        FechaRegistro = p.FechaRegistro,
                        UltModificacion = p.UltModificacion,
                        nombreCliente = cliente != null ? cliente.Nombre : p.nombreCliente,
                        EstadoPedido = p.EstadoPedido,
                        Usuario = usuario?.Nombre,
                        Mesa = mesa?.Nombre,
                        IsDelivery = p.IsDelivery,
                        // Detalles solo de la categoría específica
                        DetallePedido = await GetDetallesPorPedidoYCategoria(p.IdPedido, idCategoria)
                    };
                    resultado.Add(dto);
                }

                return (resultado, totalCount);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                return (new List<PedidoDTO>(), 0);
            }
        }


        private async Task<List<DetallePedidoDTO>> GetDetallesPorPedidoYCategoria(int idPedido, int idCategoria)
        {
            var detalles = await (from dp in _context.DETALLEPEDIDO
                                  join pl in _context.PLATO on dp.IdPlato equals pl.IdPlato
                                  join pr in _context.PROMOCION on dp.IdPromocion equals pr.IdPromocion into promociones
                                  from promocion in promociones.DefaultIfEmpty()
                                  join s in _context.SABORES on dp.IdSabor equals s.IdSabor into sabores
                                  from sabor in sabores.DefaultIfEmpty()
                                  where dp.IdPedido == idPedido && pl.IdCategoriaPlato == idCategoria
                                  select new DetallePedidoDTO
                                  {
                                      IDDetallePedido = dp.IdDetallePedido,
                                      Cantidad = dp.Cantidad,
                                      Subtotal = Convert.ToDecimal(dp.Subtotal),
                                      Comentario = dp.Comentario,
                                      IDPedido = dp.IdPedido,
                                      IDPlato = dp.IdPlato,
                                      Plato = pl.Nombre,
                                      Precio = Convert.ToDecimal(pl.Precio), // IMPORTANTE: precio unitario
                                      IDPromocion = dp.IdPromocion,
                                      Descuento = promocion != null ? Convert.ToDecimal(promocion.Descuento) : (decimal?)null,
                                      Promocion = promocion != null ? promocion.Nombre : null,
                                      IdSabor = dp.IdSabor, // IMPORTANTE: ID del sabor
                                      Sabor = sabor != null ? sabor.Nombre : null, // IMPORTANTE: nombre del sabor
                                      TipoPapas = dp.TipoPapas
                                  }).ToListAsync();

            // 2. Obtener adicionales para estos detalles
            var detalleIds = detalles.Select(d => d.IDDetallePedido).ToList();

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

            // 3. Agrupar adicionales por detalle
            var adicionalesPorDetalle = detallesAdicionales
                .GroupBy(d => d.IDDetallePedido)
                .ToDictionary(g => g.Key, g => g.ToList());

            // 4. Asignar adicionales a cada detalle
            foreach (var detalle in detalles)
            {
                if (adicionalesPorDetalle.TryGetValue(detalle.IDDetallePedido, out var adicionales))
                {
                    detalle.DetallePedidoAdicional = adicionales;
                }
            }

            return detalles;
        }

        private async Task ProcesarAdicionalesDetalle(DetallePedido detalle, DetallePedidoDTO detalleDto)
        {
            // Eliminar adicionales existentes que no están en el DTO
            var adicionalesExistentes = await _context.DETALLEPEDIDOADICIONAL
                .Where(a => a.IdDetallePedido == detalle.IdDetallePedido)
                .ToListAsync();

            var adicionalesAEliminar = adicionalesExistentes
                .Where(ae => !detalleDto.DetallePedidoAdicional.Any(ad => ad.IDDetallePedidoAdicional == ae.IdDetallePedidoAdicional))
                .ToList();

            foreach (var adicionalEliminar in adicionalesAEliminar)
            {
                var adicionalInfo = await _context.ADICIONAL.FindAsync(adicionalEliminar.IdAdicional);
                if (adicionalInfo != null)
                {
                    detalle.Subtotal -= adicionalInfo.Precio * adicionalEliminar.Cantidad;
                }
            }

            _context.DETALLEPEDIDOADICIONAL.RemoveRange(adicionalesAEliminar);

            // Procesar adicionales (actualizar existentes y agregar nuevos)
            foreach (var adicionalDto in detalleDto.DetallePedidoAdicional)
            {
                var adicional = await _context.ADICIONAL.FindAsync(adicionalDto.IDAdicional);
                if (adicional == null)
                {
                    throw new Exception($"Adicional con ID {adicionalDto.IDAdicional} no encontrado");
                }

                if (adicionalDto.IDDetallePedidoAdicional > 0) // Adicional existente
                {
                    var adicionalExistente = await _context.DETALLEPEDIDOADICIONAL
                        .FindAsync(adicionalDto.IDDetallePedidoAdicional);

                    if (adicionalExistente != null)
                    {
                        // Ajustar subtotal por diferencia en cantidad
                        var diferencia = adicionalDto.Cantidad - adicionalExistente.Cantidad;
                        detalle.Subtotal += adicional.Precio * diferencia;

                        adicionalExistente.Cantidad = adicionalDto.Cantidad;
                        _context.DETALLEPEDIDOADICIONAL.Update(adicionalExistente);
                    }
                }
                else // Nuevo adicional
                {
                    var nuevoAdicional = new DetallePedidoAdicional
                    {
                        IdDetallePedido = detalle.IdDetallePedido,
                        IdAdicional = adicionalDto.IDAdicional,
                        Cantidad = adicionalDto.Cantidad
                    };

                    detalle.Subtotal += adicional.Precio * adicionalDto.Cantidad;
                    _context.DETALLEPEDIDOADICIONAL.Add(nuevoAdicional);
                }
            }
        }
    }
}