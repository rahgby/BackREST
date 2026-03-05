using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
     public class AdicionalRepository: IAdicionalRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public AdicionalRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        public Task<List<AdicionalDTO>> getAllList(string pSearch = "")
        {
             var list = new List<AdicionalDTO>();
            try
            {
                var query = (from c in _context.ADICIONAL
                             select new AdicionalDTO
                             {
                                 IDAdicional = c.IdAdicional,
                                 Nombre = c.Nombre,
                                 Estado = c.Estado,
                                 Precio = c.Precio,
                                 Stock = c.Stock,
  
                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,

                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();
                return Task.FromResult(query);

            }catch(Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        public Task<List<AdicionalDTO>> getList(string pSearch = "")
        {
            var list = new List<AdicionalDTO>();
            try
            {
                var query = (from c in _context.ADICIONAL
                             where c.Estado
                             select new AdicionalDTO
                             {
                                 IDAdicional = c.IdAdicional,
                                 Nombre = c.Nombre,
                                 Estado = c.Estado,
                                 Precio = c.Precio,
                                 Stock = c.Stock,

                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,

                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();
                return Task.FromResult(query);

            }catch(Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        public Task<AdicionalDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.ADICIONAL
                             where c.IdAdicional == pId
                             select new AdicionalDTO
                             {
                                IDAdicional = c.IdAdicional,
                                 Nombre = c.Nombre,
                                 Estado = c.Estado,
                                 Precio = c.Precio,
                                 Stock = c.Stock,

                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,
                             }).FirstOrDefault();

                if (query == null)
                {
                    return Task.FromResult(new AdicionalDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new AdicionalDTO());
            }
        }

        public Task<ResponseCommonDTO> saveItem(AdicionalDTO pItem)
        {
            try
            {
                var item = new Adicional
                {
                    IdAdicional = pItem.IDAdicional,
                    Estado = pItem.Estado,
                    Nombre = pItem.Nombre,
                    Precio = pItem.Precio,
                    Stock = pItem.Stock,

                    FechaRegistro = pItem.FechaRegistro,
                    FechaEliminado = pItem.FechaEliminado // Agrega este campo
                };

                _context.ADICIONAL.Add(item);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Adicional guardado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear: " + ex.Message });
            }
        }

        public Task<ResponseCommonDTO> updateItem(AdicionalDTO pItem)
        {
            try
            {
                var queryChek = (from c in _context.ADICIONAL where c.IdAdicional == pItem.IDAdicional select c).FirstOrDefault();
                if (queryChek == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El Adicional no existe" });
                }

                queryChek.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? queryChek.Nombre : pItem.Nombre;
                queryChek.Estado = pItem.Estado;
                queryChek.Precio = pItem.Precio == 0 ? queryChek.Precio: pItem.Precio;
                queryChek.Stock = pItem.Stock == -1 ? queryChek.Stock : pItem.Stock;;

                queryChek.FechaEliminado = pItem.FechaEliminado ?? queryChek.FechaEliminado;
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Adicional actualizado satisfactoriamente" });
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
        var queryChk = (from c in _context.ADICIONAL
                        where c.IdAdicional == pId
                        select c).FirstOrDefault();
        
        if (queryChk == null)
        {
            return Task.FromResult(
                new ResponseCommonDTO
                {
                    success = false,
                    message = "El adicional no existe"
                }
            );
        }

        // En lugar de eliminar físicamente, realizamos eliminación lógica
        // Asumiendo que la entidad ADICIONAL tiene un campo Estado/Activo
        queryChk.Estado = false; // O queryChk.Activo = false;
        
        // Si no tienes un campo específico, puedes agregar uno de eliminación
        // queryChk.FechaEliminacion = DateTime.Now;
        // queryChk.Eliminado = true;
        
        _context.ADICIONAL.Update(queryChk);
        _context.SaveChanges();

        return Task.FromResult(
            new ResponseCommonDTO
            {
                success = true,
                message = "Adicional desactivado correctamente"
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
                message = $"Error al desactivar: {ex.Message}"
            }
        );
    }
}

    }
}
