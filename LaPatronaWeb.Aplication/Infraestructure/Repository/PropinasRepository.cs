using LaPatronaWeb.Aplication.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class PropinasRepository : IPropinasRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public PropinasRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // Implementación de getList (igual a getAllList pero con el nombre correcto)
             public Task<List<PropinasDTO>> getAllList(string pSearch = "")
        {
            var list = new List<PropinasDTO>();
            try
            {
                var query = (from c in _context.PROPINAS
                            join d in _context.USUARIO on c.IdUsuario equals d.IdUsuario
                            where c.Estado == true 
                            select new PropinasDTO 
                            {
                                IDPropina = c.IdPropina,
                                MontoPropina = c.MontoPropina,
                                FechaPropina = c.FechaPropina,
                                IDUsuario = c.IdUsuario,
                                Usuario = d.Nombre,
                                IDPedido = c.IdPedido,
                                Estado = c.Estado
                            }).Where(x => x.Usuario.Contains(pSearch) || 
                                         x.FechaPropina.ToString().Contains(pSearch) || 
                                         x.MontoPropina.ToString().Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // Implementación de getById
        public Task<PropinasDTO> getById(int pId)
        {
            try
            {
                var propina = (from c in _context.PROPINAS
                              join d in _context.USUARIO on c.IdUsuario equals d.IdUsuario
                              where c.IdPropina == pId
                              select new PropinasDTO 
                              {
                                  IDPropina = c.IdPropina,
                                  MontoPropina = c.MontoPropina,
                                  FechaPropina = c.FechaPropina,
                                  IDUsuario = c.IdUsuario,
                                  Usuario = d.Nombre,
                                  IDPedido = c.IdPedido,
                                    Estado = c.Estado
                                  
                              }).FirstOrDefault();

                return Task.FromResult(propina);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult<PropinasDTO>(null);
            }
        }

        // NUEVO MÉTODO: Obtener propina por ID de pedido
        public Task<PropinasDTO> GetPropinaPorPedido(int idPedido)
        {
            try
            {
                var propina = (from c in _context.PROPINAS
                              join d in _context.USUARIO on c.IdUsuario equals d.IdUsuario
                              where c.IdPedido == idPedido
                              select new PropinasDTO 
                              {
                                  IDPropina = c.IdPropina,
                                  MontoPropina = c.MontoPropina,
                                  FechaPropina = c.FechaPropina,
                                  IDUsuario = c.IdUsuario,
                                  Usuario = d.Nombre,
                                  IDPedido = c.IdPedido,
                                  Estado = c.Estado
                              }).FirstOrDefault();

                return Task.FromResult(propina);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult<PropinasDTO>(null);
            }
        }

        // ACTUALIZAR
        public Task<ResponseCommonDTO> updateItem(PropinasDTO pItem)
        {
            try
            {
                var queryChek = (from c in _context.PROPINAS where c.IdPropina == pItem.IDPropina select c).FirstOrDefault();
                if (queryChek == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "La propina no existe" });
                }

                queryChek.MontoPropina = pItem.MontoPropina;
                queryChek.FechaPropina = pItem.FechaPropina;
                queryChek.IdUsuario = pItem.IDUsuario == 0 ? queryChek.IdUsuario : pItem.IDUsuario;
                queryChek.IdPedido = pItem.IDPedido;
                queryChek.Estado = pItem.Estado;

                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Propina actualizada satisfactoriamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar: " + ex.Message });
            }
        }

        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var queryChk = (from c in _context.PROPINAS where c.IdPropina == pId select c).FirstOrDefault();
                if (queryChk == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "La propina no existe" });
                }

                // En lugar de eliminar, cambiamos el estado a 0
                queryChk.Estado = false;
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { 
                    success = true, 
                    message = "Propina desactivada correctamente (eliminación lógica)" 
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al desactivar: " + ex.Message });
            }
        }

        // GUARDAR
        public Task<ResponseCommonDTO> saveItem(PropinasDTO pItem)
        {
            try
            {
                var propina = new Propinas
                {
                    IdPropina = pItem.IDPropina,
                    MontoPropina = pItem.MontoPropina,
                    FechaPropina = pItem.FechaPropina,
                    IdUsuario = pItem.IDUsuario,
                    IdPedido = pItem.IDPedido,
                    Estado = pItem.Estado
                };

                _context.PROPINAS.Add(propina);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Propina guardada correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear: " + ex.Message });
            }
        }

        public async Task<decimal> GetTotalPropinasPorUsuarioHoy(int usuarioId)
        {
            try
            {
                var fechaHoy = DateTime.Today;
                var total = await _context.PROPINAS
                    .Where(p => p.IdUsuario == usuarioId && 
                              p.FechaPropina.Date == fechaHoy)
                    .SumAsync(p => p.MontoPropina);
                
                return total;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return 0m;
            }
        }


        public Task<ResponseCommonDTO> deleteAll()
        {
            try
            {
                var todasLasPropinas = _context.PROPINAS.ToList();
                
                if (!todasLasPropinas.Any())
                {
                    return Task.FromResult(new ResponseCommonDTO { success = true, message = "No hay propinas para eliminar" });
                }

                _context.PROPINAS.RemoveRange(todasLasPropinas);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { 
                    success = true, 
                    message = $"Se eliminaron {todasLasPropinas.Count} propinas correctamente" 
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al eliminar todas las propinas: " + ex.Message });
            }
        }


public async Task<decimal> GetTotalPropinasDuranteCajaActual()
        {
            try
            {
                // 1. Primero obtener la caja abierta actual
                var cajaAbierta = await _context.CAJA
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync(c => c.FechaCierre == null);

                if (cajaAbierta == null || cajaAbierta.FechaInicio == null)
                {
                    Console.WriteLine("No hay caja abierta actualmente");
                    return 0m;
                }

                Console.WriteLine($"Caja abierta encontrada: FechaInicio={cajaAbierta.FechaInicio}, ID={cajaAbierta.IdCaja}");

                // 2. Filtrar propinas dentro del rango de la caja abierta
                var totalPropinas = await _context.PROPINAS
                    .Where(p => p.FechaPropina >= cajaAbierta.FechaInicio &&
                               (cajaAbierta.FechaCierre == null || p.FechaPropina <= cajaAbierta.FechaCierre))
                    .SumAsync(p => p.MontoPropina);

                Console.WriteLine($"Total de propinas durante caja actual: {totalPropinas}");

                return totalPropinas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetTotalPropinasDuranteCajaActual: {ex}");
                return 0m;
            }
        }

        // NUEVO MÉTODO: Obtener propinas detalladas durante la caja actual (opcional)
        public async Task<List<PropinasDTO>> GetPropinasDuranteCajaActual()
        {
            try
            {
                // 1. Primero obtener la caja abierta actual
                var cajaAbierta = await _context.CAJA
                    .OrderByDescending(c => c.FechaInicio)
                    .FirstOrDefaultAsync(c => c.FechaCierre == null);

                if (cajaAbierta == null || cajaAbierta.FechaInicio == null)
                {
                    return new List<PropinasDTO>();
                }

                // 2. Obtener propinas con información del usuario
                var propinas = await (from p in _context.PROPINAS
                                      join u in _context.USUARIO on p.IdUsuario equals u.IdUsuario
                                      where p.FechaPropina >= cajaAbierta.FechaInicio &&
                                            (cajaAbierta.FechaCierre == null || p.FechaPropina <= cajaAbierta.FechaCierre)
                                      orderby p.FechaPropina descending
                                      select new PropinasDTO
                                      {
                                          IDPropina = p.IdPropina,
                                          MontoPropina = p.MontoPropina,
                                          FechaPropina = p.FechaPropina,
                                          IDUsuario = p.IdUsuario,
                                          Usuario = u.Nombre + " " + u.Apellido,
                                          IDPedido = p.IdPedido,
                                          Estado = p.Estado
                                      }).ToListAsync();

                return propinas;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en GetPropinasDuranteCajaActual: {ex}");
                return new List<PropinasDTO>();
            }
        }



        public async Task<decimal> GetTotalPropinasPorUsuario(int usuarioId)
        {
            try
            {
                return await _context.PROPINAS
                    .Where(p => p.IdUsuario == usuarioId && p.Estado == true)
                    .SumAsync(p => p.MontoPropina);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return 0m;
            }
        }
    }
}