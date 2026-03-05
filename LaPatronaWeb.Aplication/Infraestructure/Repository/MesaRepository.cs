using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class MesaRepository : IMesaRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public MesaRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<List<MesaDTO>> GetMesasParaEdicion(int idUsuario)
{
    try
    {
        // Obtener las áreas del usuario
        var areasUsuario = await _context.UsuarioAreaDetalle
            .Where(uad => uad.IdUsuario == idUsuario)
            .Select(uad => uad.IdArea)
            .ToListAsync();

        // Si el usuario no tiene áreas asignadas, retornar lista vacía
        if (!areasUsuario.Any())
            return new List<MesaDTO>();

        // 1. Mesas HABILITADAS (disponibles) - Se muestran a todos
        var mesasHabilitadas = await _context.MESA
            .Where(m => m.Estado == true 
                && m.Habilitado == true 
                && areasUsuario.Contains(m.IdArea ?? 0)
                && m.IdMesaPadre == null) // Solo mesas padre o independientes
            .Select(m => new MesaDTO
            {
                IDMesa = m.IdMesa,
                Nombre = m.Nombre,
                Estado = m.Estado,
                IDUsuario = m.IdUsuario,
                Usuario = null, // No asignado
                IDArea = m.IdArea,
                Area = _context.AREA.Where(a => a.IdArea == m.IdArea).Select(a => a.Nombre).FirstOrDefault(),
                Habilitado = m.Habilitado,
                Reservado = m.Reservado,
                Total = m.Total,
                IdMesaPadre = m.IdMesaPadre,
                IsMesaUnion = false,
                EsDelUsuario = false // No es del usuario porque está disponible
            })
            .OrderBy(m => m.Nombre)
            .ToListAsync();

        // 2. Mesas OCUPADAS POR EL USUARIO ACTUAL (Habilitado = false y IdUsuario = idUsuario)
        var mesasOcupadasPorUsuario = await _context.MESA
            .Where(m => m.Estado == true 
                && m.Habilitado == false 
                && m.IdUsuario == idUsuario
                && areasUsuario.Contains(m.IdArea ?? 0)
                && m.IdMesaPadre == null) // Solo mesas padre o independientes
            .Select(m => new MesaDTO
            {
                IDMesa = m.IdMesa,
                Nombre = m.Nombre,
                Estado = m.Estado,
                IDUsuario = m.IdUsuario,
                Usuario = _context.USUARIO.Where(u => u.IdUsuario == m.IdUsuario).Select(u => u.Nombre).FirstOrDefault(),
                IDArea = m.IdArea,
                Area = _context.AREA.Where(a => a.IdArea == m.IdArea).Select(a => a.Nombre).FirstOrDefault(),
                Habilitado = m.Habilitado,
                Reservado = m.Reservado,
                Total = m.Total,
                IdMesaPadre = m.IdMesaPadre,
                IsMesaUnion = false,
                EsDelUsuario = true // Es del usuario actual
            })
            .OrderBy(m => m.Nombre)
            .ToListAsync();

        // Combinar los resultados
        var resultado = mesasHabilitadas.Concat(mesasOcupadasPorUsuario).ToList();

        // Procesar mesas unidas
        var idsPadres = resultado.Select(m => m.IDMesa).ToList();
        
        if (idsPadres.Any())
        {
            var hijas = await _context.MESA
                .Where(m => m.IdMesaPadre != null 
                    && idsPadres.Contains(m.IdMesaPadre.Value) 
                    && m.Estado == true)
                .Select(m => new { 
                    IdPadre = m.IdMesaPadre, 
                    NombreHija = m.Nombre 
                })
                .ToListAsync();

            // Agrupar hijas por padre
            var hijasPorPadre = hijas
                .GroupBy(h => h.IdPadre)
                .ToDictionary(g => g.Key, g => g.Select(h => h.NombreHija).ToList());

            // Marcar mesas que son unión
            foreach (var mesa in resultado)
            {
                if (hijasPorPadre.ContainsKey(mesa.IDMesa))
                {
                    mesa.IsMesaUnion = true;
                    // Modificar el nombre para mostrar la unión (opcional)
                    var nombresHijas = string.Join(" + ", hijasPorPadre[mesa.IDMesa]);
                    mesa.Nombre = $"{mesa.Nombre} (+ {nombresHijas})";
                }
            }
        }

        return resultado;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en GetMesasParaEdicion: {ex.Message}");
        return new List<MesaDTO>();
    }
}
        // In MesaRepository.cs
        public async Task<ResponseCommonDTO> deleteItem(int pId)
{
    try
    {
        // Usamos FindAsync para ser consistentes con todo el proyecto
        var mesa = await _context.MESA.FindAsync(pId);

        if (mesa == null)
        {
            return new ResponseCommonDTO { success = false, message = "La mesa no existe." };
        }

        // Si estamos RECUPERANDO la mesa (Estado false -> true), no hay mucho que validar.
        // Pero si estamos ELIMINANDO (Estado true -> false), hay que proteger.
        if (mesa.Estado) 
        {
            // 1. REGLA DE ORO: FINANCIERA
            // No borrar mesa si tiene pedidos sin cobrar.
            bool tienePedidosPendientes = await _context.PEDIDO
                .AnyAsync(p => p.IdMesa == pId 
                            && p.EstadoPedido != "ABONADO" 
                            && p.EstadoPedido != "CANCELADO");

            if (tienePedidosPendientes)
            {
                return new ResponseCommonDTO { success = false, message = "No se puede eliminar: Tiene pedidos pendientes de cobro." };
            }

            // 2. REGLA DE UNIÓN: HIJA
            // Si tiene padre, es parte de una unión.
            if (mesa.IdMesaPadre != null)
            {
                return new ResponseCommonDTO { success = false, message = "No se puede eliminar: Es parte de una unión (Mesa Hija). Divídela primero." };
            }

            // 3. REGLA DE UNIÓN: MADRE
            // Si otras mesas apuntan a mí, soy madre.
            bool esMadre = await _context.MESA.AnyAsync(m => m.IdMesaPadre == pId && m.Estado == true);
            if (esMadre)
            {
                return new ResponseCommonDTO { success = false, message = "No se puede eliminar: Es una Mesa Principal con mesas unidas. Divídela primero." };
            }

            // 4. REGLA OPERATIVA
            // Si no está habilitada (y ya pasamos las validaciones de unión), es que hay gente comiendo.
            if (!mesa.Habilitado)
            {
                return new ResponseCommonDTO { success = false, message = "La mesa está ocupada/comiendo. Libérela antes de eliminar." };
            }
        }

        // --- PROCEDER CON EL SOFT DELETE / RESTORE ---
        mesa.Estado = !mesa.Estado;

        // Si la estamos eliminando, aseguramos que quede limpia por si acaso
        if (!mesa.Estado)
        {
            mesa.Habilitado = false; // La deshabilitamos para que no salga en selectores por error
            mesa.IdUsuario = null;
        }
        else
        {
            mesa.Habilitado = true; // Si la revivimos, que nazca libre
        }

        _context.MESA.Update(mesa);
        await _context.SaveChangesAsync();

        return new ResponseCommonDTO
        {
            success = true,
            message = mesa.Estado
                ? "Mesa recuperada satisfactoriamente."
                : "Mesa eliminada satisfactoriamente."
        };
    }
    catch (Exception ex)
    {
        // Loguear error real en consola
        Console.WriteLine(ex.ToString());
        return new ResponseCommonDTO
        {
            success = false,
            message = "Error interno al eliminar mesa."
        };
    }
}
        public async Task<List<MesaDTO>> getList(string pSearch = "")
        {
            var list = new List<MesaDTO>();
            try
            {
                var todasLasMesas = await (from m in _context.MESA
                                           join a in _context.AREA on m.IdArea equals a.IdArea into areaJoin
                                           from a in areaJoin.DefaultIfEmpty()
                                           join u in _context.USUARIO on m.IdUsuario equals u.IdUsuario into userJoin
                                           from u in userJoin.DefaultIfEmpty()
                                           where m.Estado == true
                                           select new MesaDTO
                                           {
                                               IDMesa = m.IdMesa,
                                               Nombre = m.Nombre,
                                               Estado = m.Estado,
                                               IDUsuario = m.IdUsuario,
                                               Usuario = u != null ? u.Nombre : null,
                                               IDArea = m.IdArea,
                                               Area = a != null ? a.Nombre : null,
                                               Habilitado = m.Habilitado,
                                               Reservado = m.Reservado,
                                               Total = m.Total,
                                               IdMesaPadre = m.IdMesaPadre
                                           }).ToListAsync();


                var idsDePadres = todasLasMesas
                                    .Where(m => m.IdMesaPadre != null)
                                    .Select(m => m.IdMesaPadre.Value)
                                    .ToHashSet();

                var mesasParaMostrar = todasLasMesas
                                        .Where(m => m.IdMesaPadre == null)
                                        .ToList();

                foreach (var mesa in mesasParaMostrar)
                {
                    if (idsDePadres.Contains(mesa.IDMesa))
                    {
                        mesa.IsMesaUnion = true;
                    }
                    else
                    {
                        mesa.IsMesaUnion = false;
                    }
                }

                if (!string.IsNullOrEmpty(pSearch))
                {
                    pSearch = pSearch.ToLower();
                    mesasParaMostrar = mesasParaMostrar.Where(x =>
                        (x.Nombre != null && x.Nombre.ToLower().Contains(pSearch)) ||
                        (x.Area != null && x.Area.ToLower().Contains(pSearch)) ||
                        (x.Usuario != null && x.Usuario.ToLower().Contains(pSearch))
                    ).ToList();
                }

                return mesasParaMostrar;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new List<MesaDTO>();
            }
        }

        public async Task<ResponseCommonDTO> UnirMesas(UnirMesasDTO input)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
              
                using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                try
                {
                
                    var mesaMadre = await _context.MESA.FindAsync(input.IdMesaPrincipal);
                    if (mesaMadre == null || !mesaMadre.Estado)
                    {
                        return new ResponseCommonDTO { success = false, message = "La mesa principal no existe o está eliminada." };
                    }

                    if (mesaMadre.IdMesaPadre != null)
                    {
                        return new ResponseCommonDTO { success = false, message = "La mesa principal ya es hija de otra unión." };
                    }

        
                    foreach (var idHija in input.IdsMesasAUnir)
                    {
                        if (idHija == input.IdMesaPrincipal) continue;

                        var mesaHija = await _context.MESA.FindAsync(idHija);
                        if (mesaHija == null || !mesaHija.Estado)
                        {
                            return new ResponseCommonDTO { success = false, message = $"La mesa {idHija} no existe." };
                        }

                        if (mesaHija.IdMesaPadre != null)
                        {
                            return new ResponseCommonDTO { success = false, message = $"La mesa {mesaHija.Nombre} YA fue unida a otra mesa hace un instante." };
                        }

            
                        bool esMadreDeOtras = await _context.MESA.AnyAsync(m => m.IdMesaPadre == mesaHija.IdMesa);
                        if (esMadreDeOtras)
                        {
                            return new ResponseCommonDTO { success = false, message = $"La mesa {mesaHija.Nombre} tiene mesas unidas a ella. Divídela primero." };
                        }

             
                        if (mesaHija.IdUsuario != null && mesaHija.IdUsuario != mesaMadre.IdUsuario)
                        {
                       
                            mesaHija.IdUsuario = mesaMadre.IdUsuario;
                        }

 
                        mesaHija.IdMesaPadre = mesaMadre.IdMesa; 
                        mesaHija.Habilitado = false;             
                        mesaHija.Total = 0;                      

                        _context.MESA.Update(mesaHija);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = "Mesas unidas correctamente."
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = $"Error al unir mesas: {ex.Message}" };
                }
            });
        }
        public async Task<ResponseCommonDTO> DividirMesas(DividirMesasDTO input)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {

                using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                try
                {

                    var mesaMadre = await _context.MESA.FindAsync(input.IdMesaPrincipal);

                    if (mesaMadre == null || !mesaMadre.Estado)
                    {
                        return new ResponseCommonDTO { success = false, message = "La mesa principal no existe o fue eliminada." };
                    }
                    var mesasHijas = await _context.MESA
                                           .Where(m => m.IdMesaPadre == input.IdMesaPrincipal && m.Estado == true)
                                           .ToListAsync();

                    if (!mesasHijas.Any())
                    {

                        return new ResponseCommonDTO { success = false, message = "Esta mesa no tiene uniones activas para dividir." };
                    }

                    foreach (var hija in mesasHijas)
                    {

                        hija.IdMesaPadre = null;
                        hija.Habilitado = true;
                        hija.IdUsuario = null;
                        hija.Total = 0;
                        _context.MESA.Update(hija);
                    }

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return new ResponseCommonDTO
                    {
                        success = true,
                        message = $"Se han liberado {mesasHijas.Count} mesas correctamente."
                    };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = $"Error al dividir mesas: {ex.Message}" };
                }
            });
        }

        public Task<List<MesaDTO>> AllMesas(string pSearch = "")
        {
            var list = new List<MesaDTO>();
            try
            {
                var query = (from m in _context.MESA
                             join a in _context.AREA on m.IdArea equals a.IdArea into areaJoin
                             from a in areaJoin.DefaultIfEmpty()
                             join u in _context.USUARIO on m.IdUsuario equals u.IdUsuario into userJoin
                             from u in userJoin.DefaultIfEmpty()
                             select new MesaDTO
                             {
                                 IDMesa = m.IdMesa,
                                 Nombre = m.Nombre,
                                 Estado = m.Estado,
                                 IDUsuario = m.IdUsuario,
                                 Usuario = u != null ? u.Nombre : null,
                                 IDArea = m.IdArea,
                                 Area = a != null ? a.Nombre : null,
                                 Habilitado = m.Habilitado,
                                 Reservado = m.Reservado,
                                 Total = m.Total
                             }).Where(x => x.Nombre.Contains(pSearch) ||
                                          (x.Area != null && x.Area.Contains(pSearch))).ToList();
                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }
        public Task<MesaDTO> getById(int pId)
        {
            try
            {
                var query = (from m in _context.MESA
                             join a in _context.AREA on m.IdArea equals a.IdArea into areaJoin
                             from a in areaJoin.DefaultIfEmpty()
                             join u in _context.USUARIO on m.IdUsuario equals u.IdUsuario into userJoin
                             from u in userJoin.DefaultIfEmpty()
                             where m.IdMesa == pId
                             select new MesaDTO
                             {
                                 IDMesa = m.IdMesa,
                                 Nombre = m.Nombre,
                                 Estado = m.Estado,
                                 IDUsuario = m.IdUsuario,
                                 Usuario = u != null ? u.Nombre : null,
                                 IDArea = m.IdArea,
                                 Area = a != null ? a.Nombre : null,
                                 Habilitado = m.Habilitado,
                                 Reservado = m.Reservado,
                                 Total = m.Total
                             }).FirstOrDefault();

                return Task.FromResult(query ?? new MesaDTO());
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new MesaDTO());
            }
        }
public async Task<(List<MesaDTO> mesas, int TotalCount)> GetMesasList(
    int? idUsuario,
    int pageNumber = 1,
    int pageSize = 10,
    string pSearch = "",
    string area = ""
)
{
    try
    {
        pSearch = pSearch?.Trim();
        area = area?.Trim();

        // 1. Validar Usuario (Igual que tenías)
        var usuarioAreas = await _context.UsuarioAreaDetalle
            .Where(uad => uad.IdUsuario == idUsuario)
            .Select(uad => uad.IdArea)
            .ToListAsync();

        if (!usuarioAreas.Any()) return (new List<MesaDTO>(), 0);

        // 2. CONSULTA BASE (SOLO PADRES E INDEPENDIENTES)
        var query = from m in _context.MESA
                    join a in _context.AREA on m.IdArea equals a.IdArea into areaJoin
                    from a in areaJoin.DefaultIfEmpty()
                    join u in _context.USUARIO on m.IdUsuario equals u.IdUsuario into userJoin
                    from u in userJoin.DefaultIfEmpty()
                    where usuarioAreas.Contains(m.IdArea ?? 0) 
                       && m.Estado == true
                       && m.IdMesaPadre == null // <--- IMPORTANTE: Ocultamos las hijas en la DB
                    select new MesaDTO
                    {
                        IDMesa = m.IdMesa,
                        Nombre = m.Nombre,
                        Estado = m.Estado,
                        IDUsuario = m.IdUsuario,
                        Usuario = u != null ? u.Nombre : null,
                        IDArea = m.IdArea,
                        Area = a != null ? a.Nombre : null,
                        Habilitado = m.Habilitado,
                        Reservado = m.Reservado,
                        Total = m.Total,
                        IdMesaPadre = m.IdMesaPadre, // <--- FALTABA ESTO
                        EsDelUsuario = m.IdUsuario == idUsuario
                    };

        // 3. Filtros
        if (!string.IsNullOrEmpty(pSearch))
        {
            query = query.Where(x => x.Nombre.Contains(pSearch) || (x.Area != null && x.Area.Contains(pSearch)));
        }
        if (!string.IsNullOrEmpty(area))
        {
            query = query.Where(x => x.Area != null && x.Area.Contains(area));
        }

        // 4. Paginación
        var totalCount = await query.CountAsync();
        
        var mesasPagina = await query
            .OrderBy(m => m.Area) // Ordenar por Área visualmente ayuda
            .ThenBy(m => m.Nombre)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var idsVisibles = mesasPagina.Select(m => m.IDMesa).ToList();

        if (idsVisibles.Any())
        {

            var hijasEncontradas = await _context.MESA
                .Where(m => m.IdMesaPadre != null && idsVisibles.Contains(m.IdMesaPadre.Value) && m.Estado == true)
                .Select(m => new { m.IdMesaPadre, m.Nombre })
                .ToListAsync();
            foreach (var mesa in mesasPagina)
            {
                var misHijas = hijasEncontradas.Where(h => h.IdMesaPadre == mesa.IDMesa).ToList();
                
                if (misHijas.Any())
                {
                    mesa.IsMesaUnion = true;
                    string nombresHijas = string.Join(" + ", misHijas.Select(h => h.Nombre));
                    mesa.Nombre = $"{mesa.Nombre} (+ {nombresHijas})";
                }
            }
        }

        return (mesasPagina, totalCount);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en GetMesasList: {ex}");
        return (new List<MesaDTO>(), 0);
    }
}

        public async Task<List<AreaMapaDTO>> GetMapaGlobalCaja()
        {
            try
            {

                var mapa = await _context.AREA
                    .Where(a => a.Activo == true)
                    .Select(a => new AreaMapaDTO
                    {
                        IdArea = a.IdArea,
                        NombreArea = a.Nombre,

                        Mesas = _context.MESA
                            .Where(m => m.IdArea == a.IdArea && m.Estado == true)
                            .Select(m => new MesaMapaDTO
                            {
                                IdMesa = m.IdMesa,
                                Nombre = m.Nombre,


                                MeseroAsignado = _context.USUARIO
                                    .Where(u => u.IdUsuario == m.IdUsuario)
                                    .Select(u => u.Nombre)
                                    .FirstOrDefault() ?? "Sin Asignar",

                                EstadoMapa = !_context.PEDIDO.Any(p => p.IdMesa == m.IdMesa && p.Estado && (p.EstadoPedido == "ENVIADO" || p.EstadoPedido == "ENTREGADO"))
                                    ? "LIBRE"
                                    : _context.PEDIDO.Where(p => p.IdMesa == m.IdMesa && p.Estado && (p.EstadoPedido == "ENVIADO" || p.EstadoPedido == "ENTREGADO"))
                                                     .All(p => p.EstadoPedido == "ENTREGADO")
                                        ? "ABONABLE"
                                        : "PREPARANDO"
                            })
                            .OrderBy(m => m.Nombre)
                            .ToList()
                    })
                    .OrderBy(a => a.NombreArea)
                    .ToListAsync();

                return mapa;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error crítico en GetMapaGlobalCaja: {ex}");
                return new List<AreaMapaDTO>();
            }
        }




        public Task<ResponseCommonDTO> saveItem(MesaDTO pItem)
        {
            try
            {
                var item = new Mesa
                {
                    Nombre = pItem.Nombre,
                    Estado = pItem.Estado,
                    IdUsuario = pItem.IDUsuario,
                    IdArea = pItem.IDArea,
                    Habilitado = pItem.Habilitado,
                    Reservado = pItem.Reservado,
                    Total = pItem.Total
                };

                _context.MESA.Add(item);
                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Mesa guardada correctamente"
                    }
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = false,
                        message = "Error al crear mesa: " + ex.Message
                    }
                );
            }
        }

        public Task<ResponseCommonDTO> updateItem(MesaDTO pItem)
        {
            try
            {
                var mesa = _context.MESA.FirstOrDefault(m => m.IdMesa == pItem.IDMesa);
                if (mesa == null)
                {
                    return Task.FromResult(
                        new ResponseCommonDTO
                        {
                            success = false,
                            message = "La mesa no existe"
                        }
                    );
                }

                mesa.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? mesa.Nombre : pItem.Nombre;
                mesa.Estado = pItem.Estado;
                mesa.IdUsuario = pItem.IDUsuario ?? mesa.IdUsuario;
                mesa.IdArea = pItem.IDArea ?? mesa.IdArea;
                mesa.Habilitado = pItem.Habilitado;
                mesa.Reservado = pItem.Reservado ?? mesa.Reservado;
                mesa.Total = pItem.Total ?? mesa.Total;

                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Mesa actualizada correctamente"
                    }
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = false,
                        message = "Error al actualizar mesa: " + ex.Message
                    }
                );
            }
        }




        public async Task<List<MesaDTO>> GetMesasDisponibles(int? idUsuario = null)
        {
            try
            {
                // Mesas habilitadas (Habilitado == true) y con estado activo (Estado == true)
                // que no están asignadas a ningún pedido activo
                var mesasDisponibles = await (from m in _context.MESA
                                              where m.Habilitado == true
                                              && m.Estado == true
                                              && !_context.PEDIDO.Any(p =>
                                                  p.IdMesa == m.IdMesa
                                                  && p.EstadoPedido != "ABONADO"
                                                  && p.EstadoPedido != "CANCELADO"
                                                  && p.Estado == true)
                                              select new MesaDTO
                                              {
                                                  IDMesa = m.IdMesa,
                                                  Nombre = m.Nombre,
                                                  Estado = m.Estado,
                                                  IDUsuario = m.IdUsuario,
                                                  IDArea = m.IdArea,
                                                  Habilitado = m.Habilitado,
                                                  Reservado = m.Reservado,
                                                  Total = m.Total
                                              }).ToListAsync();

                // Si se proporciona un ID de usuario, incluir también sus mesas asignadas
                if (idUsuario.HasValue)
                {
                    var mesasDelUsuario = await (from m in _context.MESA
                                                 join p in _context.PEDIDO on m.IdMesa equals p.IdMesa
                                                 where p.IdUsuario == idUsuario.Value
                                                 && p.EstadoPedido != "ABONADO"
                                                 && p.EstadoPedido != "CANCELADO"
                                                 && p.Estado == true
                                                 && m.Estado == true
                                                 // Agrupar por mesa para evitar duplicados
                                                 group m by m.IdMesa into g
                                                 select new MesaDTO
                                                 {
                                                     IDMesa = g.Key,
                                                     Nombre = g.First().Nombre,
                                                     Estado = g.First().Estado,
                                                     IDUsuario = g.First().IdUsuario,
                                                     IDArea = g.First().IdArea,
                                                     Habilitado = g.First().Habilitado,
                                                     Reservado = g.First().Reservado,
                                                     Total = g.First().Total,
                                                     // Indicador de que es una mesa del usuario
                                                     EsDelUsuario = true
                                                 }).ToListAsync();

                    mesasDisponibles.AddRange(mesasDelUsuario);
                }

                // Eliminar duplicados finales considerando IDMesa
                return mesasDisponibles
                    .GroupBy(m => m.IDMesa)
                    .Select(g => g.First())
                    .ToList();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetMesasDisponibles: {ex.Message}");
                return new List<MesaDTO>();
            }
        }
    }
}