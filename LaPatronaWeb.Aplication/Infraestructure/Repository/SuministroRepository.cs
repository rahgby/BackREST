
using System.Net.NetworkInformation;
using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.Extensions.Configuration;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class SuministroRepository : ISuministroRepository
    {

        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public SuministroRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            
            try {
                var queryChk = (from c in _context.SUMINISTRO
                                where c.IdSuministro == pId
                                select c).FirstOrDefault();
                if (queryChk == null)
                {
                    return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = false,
                        message = "El Suministro no existe"
                    }
                    );
                }

                _context.SUMINISTRO.Remove(queryChk);
                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Suministro eliminado satisfactoriamente"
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

        public Task<List<SuministroDTO>> getList(string pSearch = "")
        {
            var list = new List<SuministroDTO>();
            try
            {
                var query = (from c in _context.SUMINISTRO
                             join d in _context.CATEGORIASUMINISTRO on c.IdCategoria equals d.IdCategoria where c.Estado == true
                             select new SuministroDTO
                             {
                                 IDSuministro = c.IdSuministro,
                                 IDCategoria = c.IdCategoria,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Stock = c.Stock,
                                 Unidad = c.Unidad,
                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,
                                 Categoria = d.Nombre

                             }).Where(x => x.Nombre.Contains(pSearch) || x.Categoria.Contains(pSearch)).ToList();
                return Task.FromResult(query);



            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }


        public Task<List<SuministroDTO>> AllSuministros(string pSearch = "")
        {
            var list = new List<SuministroDTO>();
            try
            {
                var query = (from c in _context.SUMINISTRO
                             join d in _context.CATEGORIASUMINISTRO on c.IdCategoria equals d.IdCategoria
                             select new SuministroDTO
                             {
                                 IDSuministro = c.IdSuministro,
                                 IDCategoria = c.IdCategoria,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Stock = c.Stock,
                                 Unidad = c.Unidad,
                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,
                                 Categoria = d.Nombre

                             }).Where(x => x.Nombre.Contains(pSearch) || x.Categoria.Contains(pSearch)).ToList();
                return Task.FromResult(query);



            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        public Task<SuministroDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.SUMINISTRO
                             join d in _context.CATEGORIASUMINISTRO on c.IdCategoria equals d.IdCategoria
                             where c.IdSuministro == pId
                             select new SuministroDTO
                             {
                                 IDSuministro = c.IdSuministro,
                                 IDCategoria = c.IdCategoria,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Stock = c.Stock,
                                 Unidad = c.Unidad,
                                 FechaRegistro = c.FechaRegistro,
                                 FechaEliminado = c.FechaEliminado,
                                 Categoria = d.Nombre
                             }).FirstOrDefault();
                if (query == null)
                {
                    return Task.FromResult(new SuministroDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }

            }
            catch (Exception ex)
            {

                Console.WriteLine(ex.ToString());
                return Task.FromResult(new SuministroDTO());

            }
        }


        public Task<ResponseCommonDTO> saveItem(SuministroDTO pItem)
        {
            try
            {
                var item = new Suministro();
                item.IdSuministro = pItem.IDSuministro;
                item.IdCategoria = pItem.IDCategoria;
                item.Estado = pItem.Estado;
                item.Nombre = pItem.Nombre;
                item.Stock = pItem.Stock;
                item.Unidad = pItem.Unidad;
                item.FechaRegistro = pItem.FechaRegistro;
           
                _context.SUMINISTRO.Add(item);
                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO { success = true, message = "Suministro guardado correctamente" }
                );

            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear " + ex.Message });
            }

        }

        public Task<ResponseCommonDTO> updateItem(SuministroDTO pItem)
        {
            try
            {
                var queryChek = (from c in _context.SUMINISTRO where c.IdSuministro == pItem.IDSuministro select c).FirstOrDefault();
                //devuelve el suministro si existe
                if (queryChek == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El suministro no existe" });

                }

                queryChek.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? queryChek.Nombre : pItem.Nombre; //si esta nulo O VACIO
                queryChek.Estado = pItem.Estado;
                queryChek.IdCategoria = pItem.IDCategoria == 0 ? queryChek.IdCategoria : pItem.IDCategoria; //categoria 0 no existe
                queryChek.Stock = pItem.Stock == -1 ? queryChek.Stock : pItem.Stock;
                queryChek.Unidad = string.IsNullOrEmpty(pItem.Unidad) ? queryChek.Unidad : pItem.Unidad;
                queryChek.FechaEliminado = pItem.FechaEliminado ?? queryChek.FechaEliminado; // Si es null, mantiene el valor anterior
                _context.SaveChanges();

                 return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Suministro actualizado satisfactoriamente"
                    }
                );




            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar " +ex.Message });


            }
           
        }
    }

}
