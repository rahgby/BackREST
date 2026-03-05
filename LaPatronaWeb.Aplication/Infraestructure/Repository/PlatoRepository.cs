using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Data.Common;
using System.Linq;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class PlatoRepository : IPlatoRepository
    {

        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public PlatoRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }






        public Task<List<PlatoDTO>> getList(string pSearch = "")//podria ser optimizado
        {
            var list = new List<PlatoDTO>();
            try
            {
                var query = (from c in _context.PLATO
                             join d in _context.CATEGORIAPLATO on c.IdCategoriaPlato equals d.IdCategoriaPlato
                             where c.Estado == true
                             select new PlatoDTO
                             {
                                 IDPlato = c.IdPlato,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Descripcion = c.Descripcion,
                                 Stock = c.Stock,
                                 IDCategoria = c.IdCategoriaPlato,
                                 Precio = c.Precio,
                                 ImgRuta = c.ImgRuta,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaRegistro,
                                 Categoria = d.Nombre
                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();

                //obtener el detalle de adicionales
                foreach (var item in query)
                {
                    var detalle = (from c in _context.DETALLEPLATOADICIONAL
                                   join d in _context.ADICIONAL on c.IdAdicional equals d.IdAdicional
                                   where c.IdPlato == item.IDPlato && d.Estado == true
                                   select new DetalleAdicionalPlatoDTO
                                   {
                                       IDDetalle = c.IdDetalle,
                                       IDPlato = c.IdPlato,
                                       IDAdicional = c.IdAdicional,
                                       Nombre = d.Nombre,
                                       Precio = d.Precio

                                   }).ToList();
                    item.DetalleAdicional = detalle;
                }
                return Task.FromResult(query);
            }
            catch (Exception ex)
            {

                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }


      public async Task<(List<PlatoDTO> platos, int TotalCount)> GetPlatosList(
    int pageNumber = 1,
    int pageSize = 10,
    string pSearch = "",
    int idCategoria = 0
)
{
    try
    {
        pSearch = pSearch?.Trim().ToLower();

        var query = from c in _context.PLATO
                    join d in _context.CATEGORIAPLATO on c.IdCategoriaPlato equals d.IdCategoriaPlato
                    where c.Estado == true && c.Stock > 0
                    select new PlatoDTO
                    {
                        IDPlato = c.IdPlato,
                        Estado = c.Estado,
                        Nombre = c.Nombre,
                        Descripcion = c.Descripcion,
                        Stock = c.Stock,
                        IDCategoria = c.IdCategoriaPlato,
                        Precio = c.Precio,
                        ImgRuta = c.ImgRuta,
                        FechaEliminado = c.FechaEliminado,
                        FechaRegistro = c.FechaRegistro,
                        Categoria = d.Nombre
                    };

        if (idCategoria > 0)
        {
            query = query.Where(x => x.IDCategoria == idCategoria);
        }

        if (!string.IsNullOrEmpty(pSearch))
        {
            // SOLUCIÓN EQUILIBRADA:
            // Buscamos que el nombre CONTENGA la palabra, pero quitamos la descripción 
            // del filtro de búsqueda o la hacemos más específica para evitar los "randoms".
            query = query.Where(x => x.Nombre.ToLower().Contains(pSearch) || 
                                     x.Descripcion.ToLower().Contains(" " + pSearch + " "));
        }

        var totalCount = await query.CountAsync();

        var platos = await query
            .OrderBy(p => p.Nombre)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Mantenemos tu carga de detalles (Adicionales y Sabores)
        foreach (var item in platos)
        {
            item.DetalleAdicional = await (from da in _context.DETALLEPLATOADICIONAL
                                           join a in _context.ADICIONAL on da.IdAdicional equals a.IdAdicional
                                           where da.IdPlato == item.IDPlato && a.Estado == true
                                           select new DetalleAdicionalPlatoDTO
                                           {
                                               IDDetalle = da.IdDetalle,
                                               IDPlato = da.IdPlato,
                                               IDAdicional = da.IdAdicional,
                                               Nombre = a.Nombre,
                                               Precio = a.Precio
                                           }).ToListAsync();

            item.DetalleSabores = await (from s in _context.SABORES
                                         where s.IdPlato == item.IDPlato && s.Estado == true
                                         select new SaboresDTO
                                         {
                                             IDSabor = s.IdSabor,
                                             Nombre = s.Nombre,
                                             IDPlato = s.IdPlato,
                                             Plato = item.Nombre,
                                             Estado = s.Estado
                                         }).ToListAsync();
        }

        return (platos, totalCount);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en GetPlatosList: {ex.Message}");
        return (new List<PlatoDTO>(), 0);
    }
}


        public Task<List<PlatoDTO>> getAllList(string pSearch = "")
        {
            var list = new List<PlatoDTO>();
            try
            {
                var query = (from c in _context.PLATO
                             join d in _context.CATEGORIAPLATO on c.IdCategoriaPlato equals d.IdCategoriaPlato
                             select new PlatoDTO
                             {
                                 IDPlato = c.IdPlato,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Descripcion = c.Descripcion,
                                 Stock = c.Stock,
                                 IDCategoria = c.IdCategoriaPlato,
                                 Precio = c.Precio,
                                 ImgRuta = c.ImgRuta,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaRegistro,
                                 Categoria = d.Nombre




                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();




                return Task.FromResult(query);

            }
            catch (Exception ex)
            {

                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }



        }

        public Task<PlatoDTO> getById(int pId)
        {
            try
            {
                var query = (from p in _context.PLATO
                             join c in _context.CATEGORIAPLATO on p.IdCategoriaPlato equals c.IdCategoriaPlato
                             where p.IdPlato == pId
                             select new PlatoDTO
                             {
                                 IDPlato = p.IdPlato,
                                 Nombre = p.Nombre,
                                 Descripcion = p.Descripcion,
                                 Estado = p.Estado,
                                 Precio = p.Precio,
                                 Stock = p.Stock,
                                 ImgRuta = p.ImgRuta,
                                 FechaRegistro = p.FechaRegistro,
                                 FechaEliminado = p.FechaEliminado ?? null,
                                 IDCategoria = p.IdCategoriaPlato,
                                 Categoria = c.Nombre
                             }).FirstOrDefault();

                if (query == null)
                {
                    return Task.FromResult(new PlatoDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new PlatoDTO());
            }
        }




        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var plato = _context.PLATO.FirstOrDefault(c => c.IdPlato == pId);
                if (plato == null)
                {
                    return Task.FromResult(
                        new ResponseCommonDTO
                        {
                            success = false,
                            message = "El Plato no existe"
                        }
                    );
                }

                // Cambiar el estado a false en lugar de eliminar
                plato.Estado = false; // Asume que tu entidad PLATO tiene una propiedad Estado
                _context.PLATO.Update(plato);
                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Plato desactivado satisfactoriamente"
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
                        message = ex.Message
                    }
                );
            }
        }
        public Task<ResponseCommonDTO> saveItem(PlatoDTO pItem)
        {
            try
            {
                var plato = new Plato
                {
                    IdPlato = pItem.IDPlato,
                    Nombre = pItem.Nombre,
                    Estado = pItem.Estado,
                    Precio = (decimal)pItem.Precio,
                    Descripcion = pItem.Descripcion,
                    Stock = pItem.Stock,
                    ImgRuta = pItem.ImgRuta,
                    FechaRegistro = pItem.FechaRegistro,
                    FechaEliminado = pItem.FechaEliminado,
                    IdCategoriaPlato = pItem.IDCategoria
                };

                _context.PLATO.Add(plato);
                _context.SaveChanges();

                int platoId = plato.IdPlato;
                if (pItem.DetalleAdicional != null)
                {
                    foreach (var item in pItem.DetalleAdicional)
                    {
                        var oDetalle = new DetallePlatoAdicional();
                        oDetalle.IdAdicional = item.IDAdicional;
                        oDetalle.IdPlato = platoId;
                        _context.DETALLEPLATOADICIONAL.Add(oDetalle);
                        _context.SaveChanges();
                    }

                }




                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Plato guardado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear el plato: " + ex.Message });
            }
        }

        public Task<ResponseCommonDTO> updateItem(PlatoDTO pItem)
        {
            try
            {
                var queryCheck = _context.PLATO.FirstOrDefault(p => p.IdPlato == pItem.IDPlato);

                // Si no existe, retornar error
                if (queryCheck == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El plato no existe" });
                }

                // Actualizar solo los campos que tienen un valor válido
                queryCheck.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? queryCheck.Nombre : pItem.Nombre;
                queryCheck.Descripcion = string.IsNullOrEmpty(pItem.Descripcion) ? queryCheck.Descripcion : pItem.Descripcion;
                queryCheck.Estado = pItem.Estado;
                queryCheck.Precio = pItem.Precio == 0 ? queryCheck.Precio : pItem.Precio;
                queryCheck.Stock = pItem.Stock == -1 ? queryCheck.Stock : pItem.Stock;
                queryCheck.ImgRuta = string.IsNullOrEmpty(pItem.ImgRuta) ? queryCheck.ImgRuta : pItem.ImgRuta;
                queryCheck.FechaEliminado = pItem.FechaEliminado ?? queryCheck.FechaEliminado;
                queryCheck.IdCategoriaPlato = pItem.IDCategoria == 0 ? queryCheck.IdCategoriaPlato : pItem.IDCategoria;

                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO
                {
                    success = true,
                    message = "Plato actualizado correctamente"
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar el plato: " + ex.Message });
            }
        }


       public Task<ResponseCommonDTO> verificarStock(int idPlato, int cantidadRequerida)
{
    try
    {
        Console.WriteLine($"\n    [verificarStock] Llamada recibida:");
        Console.WriteLine($"    [verificarStock]   - idPlato: {idPlato}");
        Console.WriteLine($"    [verificarStock]   - cantidadRequerida: {cantidadRequerida}");
        
        // Buscar el plato por ID
        var plato = _context.PLATO.FirstOrDefault(p => p.IdPlato == idPlato);

        if (plato == null)
        {
            Console.WriteLine($"    [verificarStock]   ✗ El plato no existe");
            return Task.FromResult(new ResponseCommonDTO
            {
                success = false,
                message = "El plato no existe"
            });
        }

        Console.WriteLine($"    [verificarStock]   - Plato encontrado: {plato.Nombre}");
        Console.WriteLine($"    [verificarStock]   - Stock actual: {plato.Stock}");
        Console.WriteLine($"    [verificarStock]   - Estado: {(plato.Estado ? "Activo" : "Inactivo")}");

        // Verificar si el plato está activo
        if (!plato.Estado)
        {
            Console.WriteLine($"    [verificarStock]   ✗ El plato no está disponible");
            return Task.FromResult(new ResponseCommonDTO
            {
                success = false,
                message = "El plato no está disponible"
            });
        }

        // Verificar stock
        if (plato.Stock >= cantidadRequerida)
        {
            Console.WriteLine($"    [verificarStock]   ✓ Stock suficiente ({plato.Stock} >= {cantidadRequerida})");
            return Task.FromResult(new ResponseCommonDTO
            {
                success = true,
                message = "Stock disponible"
            });
        }
        else
        {
            Console.WriteLine($"    [verificarStock]   ✗ Stock insuficiente ({plato.Stock} < {cantidadRequerida})");
            Console.WriteLine($"    [verificarStock]   Faltan: {cantidadRequerida - plato.Stock} unidades");
            return Task.FromResult(new ResponseCommonDTO
            {
                success = false,
                message = $"Stock insuficiente de {plato.Nombre}. Disponible: {plato.Stock}, Requerido: {cantidadRequerida}"
            });
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"    [verificarStock]   ✗✗✗ EXCEPCIÓN ✗✗✗");
        Console.WriteLine($"    [verificarStock]   {ex.Message}");
        Console.WriteLine($"    [verificarStock]   {ex.StackTrace}");
        
        return Task.FromResult(new ResponseCommonDTO
        {
            success = false,
            message = "Error al verificar el stock: " + ex.Message
        });
    }
}


        public Task<ResponseCommonDTO> addAdicionales(int idPlato, List<int> idAdicionales)
        {
            try
            {
                // 1) Verificar si el plato existe y está activo
                var plato = _context.PLATO.FirstOrDefault(p => p.IdPlato == idPlato && p.Estado);
                if (plato == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error: el plato no existe" });
                }

                // 2) Obtener adicionales válidos (que existen y están activos)
                var adicionalesValidos = _context.ADICIONAL
                    .Where(a => idAdicionales.Contains(a.IdAdicional) && a.Estado)
                    .Select(a => a.IdAdicional)
                    .ToList();

                // 3) Obtener adicionales actuales del plato en la base de datos
                var adicionalesExistentes = _context.DETALLEPLATOADICIONAL
                    .Where(d => d.IdPlato == idPlato)
                    .Select(d => d.IdAdicional)
                    .ToList();

                // Si no hay adicionales seleccionados, eliminar todos los actuales
                if (!adicionalesValidos.Any())
                {
                    if (adicionalesExistentes.Any()) // Solo eliminamos si hay algo que borrar
                    {
                        _context.DETALLEPLATOADICIONAL.RemoveRange(
                            _context.DETALLEPLATOADICIONAL.Where(d => d.IdPlato == idPlato)
                        );
                        _context.SaveChanges();
                        return Task.FromResult(new ResponseCommonDTO { success = true, message = "Todos los adicionales han sido eliminados" });
                    }
                    return Task.FromResult(new ResponseCommonDTO { success = true, message = "No hay adicionales para eliminar" });
                }

                // 4) Determinar nuevos adicionales a agregar
                var nuevosAdicionales = adicionalesValidos.Except(adicionalesExistentes)
                    .Select(idAdicional => new DetallePlatoAdicional
                    {
                        IdPlato = idPlato,
                        IdAdicional = idAdicional
                    })
                    .ToList();

                // 5) Determinar adicionales a eliminar
                var adicionalesAEliminar = adicionalesExistentes.Except(adicionalesValidos)
                    .ToList();

                // Si hay adicionales a eliminar, eliminarlos
                if (adicionalesAEliminar.Any())
                {
                    _context.DETALLEPLATOADICIONAL.RemoveRange(
                        _context.DETALLEPLATOADICIONAL
                            .Where(d => d.IdPlato == idPlato && adicionalesAEliminar.Contains(d.IdAdicional))
                    );
                }

                // Si hay adicionales nuevos, agregarlos
                if (nuevosAdicionales.Any())
                {
                    _context.DETALLEPLATOADICIONAL.AddRange(nuevosAdicionales);
                }

                // Guardar cambios si hubo modificaciones
                if (nuevosAdicionales.Any() || adicionalesAEliminar.Any())
                {
                    _context.SaveChanges();
                    return Task.FromResult(new ResponseCommonDTO { success = true, message = "Adicionales actualizados correctamente" });
                }

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "No hubo cambios en los adicionales" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar adicionales: " + ex.Message });
            }
        }


    }

}