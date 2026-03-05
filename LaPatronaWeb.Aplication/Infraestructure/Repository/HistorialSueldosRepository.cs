using LaPatronaWeb.Aplication.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class HistorialSueldosRepository : IHistorialSueldosRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        private readonly IPropinasRepository _propinasRepository;
        public HistorialSueldosRepository(ConfigContext context, IConfiguration configuration, IPropinasRepository propinasRepository)
        {
            _context = context;
            _configuration = configuration;
            _propinasRepository = propinasRepository;
        }

        public async Task<List<HistorialSueldosDTO>> getList(string pSearch = "")
        {
            try
            {
                var query = await (from h in _context.HISTORIALSUELDOS
                                 join u in _context.USUARIO on h.IdUsuario equals u.IdUsuario
                                 where u.Estado == true
                                 orderby h.FechaCalculo descending
                                 select new HistorialSueldosDTO
                                 {
                                     IdHistorial = h.IdHistorial,
                                     IdUsuario = h.IdUsuario,
                                     Sueldo = u.Sueldo ?? 0,
                                     TotalPropinas = h.TotalPropinas,
                                     Bonos = h.Bonos,
                                     Descuentos = h.Descuentos,
                                     SueldoNeto = h.SueldoNeto,
                                     FechaCalculo = h.FechaCalculo,
                                     Usuario = u.Nombre + " " + u.Apellido
                                 }).ToListAsync();

                if (!string.IsNullOrEmpty(pSearch))
                {
                    query = query.Where(x => x.Usuario.Contains(pSearch) || 
                                           x.FechaCalculo.ToString().Contains(pSearch) || 
                                           x.SueldoNeto.ToString().Contains(pSearch)).ToList();
                }

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new List<HistorialSueldosDTO>();
            }
        }

        public async Task<HistorialSueldosDTO> getById(int pId)
        {
            try
            {
                return await (from h in _context.HISTORIALSUELDOS
                            join u in _context.USUARIO on h.IdUsuario equals u.IdUsuario
                            where h.IdHistorial == pId
                            select new HistorialSueldosDTO
                            {
                                IdHistorial = h.IdHistorial,
                                IdUsuario = h.IdUsuario,
                                Sueldo = u.Sueldo ?? 0,
                                TotalPropinas = h.TotalPropinas,
                                Bonos = h.Bonos,
                                Descuentos = h.Descuentos,
                                SueldoNeto = h.SueldoNeto,
                                FechaCalculo = h.FechaCalculo,
                                Usuario = u.Nombre + " " + u.Apellido
                            }).FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return null;
            }
        }

        public async Task<ResponseCommonDTO> saveItem(HistorialSueldosDTO pItem)
        {
            try
            {
                // Obtener el usuario
                var usuario = await _context.USUARIO
                    .FirstOrDefaultAsync(u => u.IdUsuario == pItem.IdUsuario);
                
                if (usuario == null)
                {
                    return new ResponseCommonDTO 
                    { 
                        success = false, 
                        message = "Usuario no encontrado" 
                    };
                }

                // Calcular total de propinas del día (si no se proporciona)
                var totalPropinas = pItem.TotalPropinas > 0 ? pItem.TotalPropinas : 
                    await _context.PROPINAS
                        .Where(p => p.IdUsuario == pItem.IdUsuario && 
                                   p.FechaPropina.Date == DateTime.Today.Date)
                        .SumAsync(p => p.MontoPropina);

                // Crear nuevo registro de historial
                var historial = new HistorialSueldos
                {
                    IdUsuario = pItem.IdUsuario,
                    TotalPropinas = totalPropinas,
                    Bonos = pItem.Bonos,
                    Descuentos = pItem.Descuentos,
                    SueldoNeto = (usuario.Sueldo ?? 0) + totalPropinas + pItem.Bonos - pItem.Descuentos,
                    FechaCalculo = pItem.FechaCalculo,
                };

                await _context.HISTORIALSUELDOS.AddAsync(historial);
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO 
                { 
                    success = true, 
                    message = "Pago registrado correctamente"
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO 
                { 
                    success = false, 
                    message = "Error al registrar el pago: " + ex.Message 
                };
            }
        }

        public async Task<ResponseCommonDTO> updateItem(HistorialSueldosDTO pItem)
        {
            try
            {
                var historialExistente = await _context.HISTORIALSUELDOS
                    .FirstOrDefaultAsync(h => h.IdHistorial == pItem.IdHistorial);
                
                if (historialExistente == null)
                {
                    return new ResponseCommonDTO 
                    { 
                        success = false, 
                        message = "No se encontró el registro de pago" 
                    };
                }

                // Obtener el usuario para el sueldo base
                var usuario = await _context.USUARIO
                    .FirstOrDefaultAsync(u => u.IdUsuario == pItem.IdUsuario);

                if (usuario == null)
                {
                    return new ResponseCommonDTO 
                    { 
                        success = false, 
                        message = "Usuario no encontrado" 
                    };
                }

                // Actualizar valores
                historialExistente.Bonos = pItem.Bonos;
                historialExistente.Descuentos = pItem.Descuentos;
                historialExistente.TotalPropinas = pItem.TotalPropinas;
                historialExistente.SueldoNeto = (usuario.Sueldo ?? 0) + 
                                              pItem.TotalPropinas + 
                                              pItem.Bonos - 
                                              pItem.Descuentos;
                
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO 
                { 
                    success = true, 
                    message = "Registro de pago actualizado correctamente" 
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO 
                { 
                    success = false, 
                    message = "Error al actualizar: " + ex.Message 
                };
            }
        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var historial = new HistorialSueldos { IdHistorial = pId };
                _context.HISTORIALSUELDOS.Attach(historial);
                _context.HISTORIALSUELDOS.Remove(historial);
                
                await _context.SaveChangesAsync();
                
                return new ResponseCommonDTO 
                { 
                    success = true, 
                    message = "Registro de pago eliminado correctamente" 
                };
            }
            catch (DbUpdateConcurrencyException)
            {
                return new ResponseCommonDTO 
                { 
                    success = false, 
                    message = "El registro ya fue eliminado o no existe" 
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return new ResponseCommonDTO 
                { 
                    success = false, 
                    message = "Error al eliminar: " + ex.Message 
                };
            }
        }





public async Task<HistorialSueldosDTO?> GetByUsuarioId(int usuarioId)
{
    try
    {
        // Verificar si el repositorio está disponible
        if (_propinasRepository == null)
        {
            throw new InvalidOperationException("PropinasRepository no ha sido inicializado");
        }

        // Obtener el usuario
        var usuario = await _context.USUARIO
            .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);
        
        if (usuario == null) return null;

        // Calcular el total de TODAS las propinas del usuario
        var totalPropinas = await _propinasRepository.GetTotalPropinasPorUsuario(usuarioId);

        // Obtener el último historial de sueldos
        var historial = await _context.HISTORIALSUELDOS
            .Where(h => h.IdUsuario == usuarioId)
            .OrderByDescending(h => h.FechaCalculo)
            .FirstOrDefaultAsync();

        // Si no existe historial, crear un DTO con datos básicos
        if (historial == null)
        {
            return new HistorialSueldosDTO
            {
                IdUsuario = usuarioId,
                Sueldo = usuario.Sueldo ?? 0,
                TotalPropinas = totalPropinas,
                Bonos = 0,
                Descuentos = 0,
                SueldoNeto = (usuario.Sueldo ?? 0) + totalPropinas,
                FechaCalculo = DateTime.Now,
                Usuario = $"{usuario.Nombre} {usuario.Apellido}"
            };
        }

        // Si existe historial, devolverlo con el total actualizado de propinas
        return new HistorialSueldosDTO
        {
            IdHistorial = historial.IdHistorial,
            IdUsuario = usuarioId,
            Sueldo = usuario.Sueldo ?? 0,
            TotalPropinas = totalPropinas,
            Bonos = historial.Bonos,
            Descuentos = historial.Descuentos,
            SueldoNeto = (usuario.Sueldo ?? 0) + totalPropinas + historial.Bonos - historial.Descuentos,
            FechaCalculo = historial.FechaCalculo,
            Usuario = $"{usuario.Nombre} {usuario.Apellido}"
        };
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error en GetByUsuarioId: {ex}");
        return null;
    }
}
        
    }
}