using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Core.Entities;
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
    public class DiaRepository : IDiaRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public DiaRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var dia = _context.DIA.FirstOrDefault(c => c.IdDia == pId);
                if (dia == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El día de descanso no existe" });
                }

                _context.DIA.Remove(dia);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Día de descanso eliminado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al eliminar: " + ex.Message });
            }
        }

        public Task<DiaDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.DIA
                             where c.IdDia == pId
                             select new DiaDTO
                             {
                                 IDDia = c.IdDia,
                                 Nombre = c.Nombre
                             }).FirstOrDefault();

                if (query == null)
                {
                    return Task.FromResult(new DiaDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new DiaDTO());
            }
        }

        public Task<List<DiaDTO>> getList(string pSearch = "")
        {
            var list = new List<DiaDTO>();
            try
            {
                var query = (from c in _context.DIA
                             select new DiaDTO
                             {
                                 IDDia = c.IdDia,
                                 Nombre = c.Nombre
                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        public Task<ResponseCommonDTO> saveItem(DiaDTO pItem)
        {
            try
            {
                var dia = new Dia
                {
                    IdDia = pItem.IDDia,
                    Nombre = pItem.Nombre
                };

                _context.DIA.Add(dia);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Día de descanso guardado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al guardar: " + ex.Message });
            }
        }

        public Task<ResponseCommonDTO> updateItem(DiaDTO pItem)
        {
            try
            {
                var dia = _context.DIA.FirstOrDefault(c => c.IdDia == pItem.IDDia);
                if (dia == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El día de descanso no existe" });
                }

                dia.Nombre = pItem.Nombre;
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Día de descanso actualizado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar: " + ex.Message });
            }
        }
    }
}