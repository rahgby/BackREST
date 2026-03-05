using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{

    public class AreaRepository : IAreaRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public AreaRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var area = await _context.AREA
                    .FirstOrDefaultAsync(a => a.IdArea == pId && a.Activo);

                if (area == null)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "El área no existe o ya está desactivada"
                    };
                }

                bool tieneMesasActivas = await _context.MESA
                    .AnyAsync(m => m.IdArea == pId && m.Estado);

                if (tieneMesasActivas)
                {
                    return new ResponseCommonDTO
                    {
                        success = false,
                        message = "No se puede desactivar el área: tiene mesas activas"
                    };
                }

                area.Activo = false;
                await _context.SaveChangesAsync();

                return new ResponseCommonDTO
                {
                    success = true,
                    message = "Área desactivada correctamente"
                };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO
                {
                    success = false,
                    message = "Error al desactivar el área: " + ex.Message
                };
            }
        }

        public Task<AreaDTO> getById(int pId)
        {
            throw new NotImplementedException();
        }
        public async Task<List<int>> AsignarAreasAsync(AsignarAreaDTO dto)
        {
            var usuario = await _context.USUARIO
                .FirstOrDefaultAsync(u => u.IdUsuario == dto.IdUsuario && u.Estado);

            if (usuario == null)
                throw new UnauthorizedAccessException("Usuario inactivo o inexistente");

            // 1️⃣ Eliminar TODAS las áreas actuales del usuario
            var asignacionesExistentes = await _context.UsuarioAreaDetalle
                .Where(uad => uad.IdUsuario == dto.IdUsuario)
                .ToListAsync();

            _context.UsuarioAreaDetalle.RemoveRange(asignacionesExistentes);

            // 2️⃣ Si viene vacío, significa "sin áreas"
            if (dto.AreaIds == null || !dto.AreaIds.Any())
            {
                await _context.SaveChangesAsync();
                return new List<int>();
            }

            // 3️⃣ Validar áreas activas
            var areasValidas = await _context.AREA
                .Where(a => dto.AreaIds.Contains(a.IdArea) && a.Activo)
                .Select(a => a.IdArea)
                .Distinct()
                .ToListAsync();

            // 4️⃣ Insertar nuevas asignaciones
            foreach (var areaId in areasValidas)
            {
                _context.UsuarioAreaDetalle.Add(new UsuarioAreaDetalle
                {
                    IdUsuario = dto.IdUsuario,
                    IdArea = areaId,
                    FechaAsignacion = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            return areasValidas;
        }
        public async Task<bool> EliminarAreaAsync(int idUsuario, int idArea)
        {

            var usuario = await _context.USUARIO
                .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Estado);

            if (usuario == null)
                throw new UnauthorizedAccessException("Usuario inactivo o inexistente");


            var asignacion = await _context.UsuarioAreaDetalle
                .FirstOrDefaultAsync(uad => uad.IdUsuario == idUsuario
                                        && uad.IdArea == idArea);

            if (asignacion == null)
                return false;

            _context.UsuarioAreaDetalle.Remove(asignacion);
            await _context.SaveChangesAsync();

            return true;
        }




        public async Task<AreaDTO> getAreaConUsuarios(int id)
        {
            try
            {
                var area = await _context.AREA
            .AsNoTracking()
            .Where(a => a.IdArea == id && a.Activo)
            .Select(a => new AreaDTO
            {
                IDArea = a.IdArea,
                Nombre = a.Nombre,
                Activo = a.Activo,
                UsuariosArea = (
                    from uad in _context.UsuarioAreaDetalle.AsNoTracking()
                    join u in _context.USUARIO.AsNoTracking() on uad.IdUsuario equals u.IdUsuario
                    where uad.IdArea == a.IdArea && u.Estado
                    select new UsuarioAreaDetalleDTO
                    {
                        IDUsuarioAreaDetalle = uad.IdUsuarioAreaDetalle,
                        IDUsuario = u.IdUsuario,
                        IDArea = uad.IdArea,
                        FechaAsignacion = uad.FechaAsignacion,
                        Nombre = u.Nombre + " " + u.Apellido
                    }
                ).ToList()
            })
            .FirstOrDefaultAsync();


                return area;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en getAreaConUsuarios: {ex.Message}");
                throw;
            }
        }


        //activos
        public async Task<List<AreaDTO>> getListSinUsuarios(string pSearch = "")
        {
            try
            {
                // Consulta para obtener las áreas
                var query = _context.AREA
                    .Where(a => a.Activo && string.IsNullOrEmpty(pSearch) || a.Activo && a.Nombre.Contains(pSearch))
                    .Select(a => new AreaDTO
                    {
                        IDArea = a.IdArea,
                        Nombre = a.Nombre
                    })
                    .ToList();

                return query;
            }
            catch (Exception ex)
            {
                // Registrar el error
                Console.WriteLine($"Error en getList: {ex.Message}");
                throw; // Relanzar la excepción para que el controlador la maneje
            }
        }

        public async Task<List<AreaDTO>> getList(string pSearch = "")
        {
            try
            {
                var query = await _context.AREA
                    .Where(a => a.Activo && (string.IsNullOrEmpty(pSearch) || a.Nombre.Contains(pSearch)))
                    .Select(a => new AreaDTO
                    {
                        IDArea = a.IdArea,
                        Nombre = a.Nombre,
                        Activo = a.Activo,
                        UsuariosArea = (
                            from uad in _context.UsuarioAreaDetalle
                            join u in _context.USUARIO on uad.IdUsuario equals u.IdUsuario
                            where uad.IdArea == a.IdArea && u.Estado
                            select new UsuarioAreaDetalleDTO
                            {
                                IDUsuarioAreaDetalle = uad.IdUsuarioAreaDetalle,
                                IDUsuario = u.IdUsuario,
                                Nombre = u.Nombre + " " + u.Apellido,
                                FechaAsignacion = uad.FechaAsignacion
                            }
                        ).ToList()
                    })
                    .ToListAsync();

                return query;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en getList: {ex.Message}");
                throw;
            }
        }

        public Task<ResponseCommonDTO> saveItem(AreaDTO pItem)
        {
            try
            {
                var area = new Area();
                area.IdArea = pItem.IDArea;
                area.Nombre = pItem.Nombre;
                _context.AREA.Add(area);
                _context.SaveChanges();

                return Task.FromResult(
                   new ResponseCommonDTO { success = true, message = "Area Guardado correctamente" }
               );

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear " + ex.Message });
            }
        }




        public async Task<List<AreaDTO>> getListMisAreas(int idUsuario)
        {
            var usuario = await _context.USUARIO
                .Where(u => u.IdUsuario == idUsuario && u.Estado)
                .FirstOrDefaultAsync();

            if (usuario == null)
                throw new UnauthorizedAccessException("Usuario inactivo o inexistente");

            return await (from uad in _context.UsuarioAreaDetalle
                          join a in _context.AREA on uad.IdArea equals a.IdArea
                          where uad.IdUsuario == idUsuario && a.Activo
                          select new AreaDTO
                          {
                              IDArea = a.IdArea,
                              Nombre = a.Nombre,
                              Activo = a.Activo,
                          })
                         .ToListAsync();
        }


        public Task<ResponseCommonDTO> updateItem(AreaDTO pItem)
        {
            throw new NotImplementedException();
        }




    }


}