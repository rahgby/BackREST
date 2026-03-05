using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.Extensions.Configuration;
using System.Linq;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class CategoriaPlatoRepository : ICategoriaPlatoRepository
    {

        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public CategoriaPlatoRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        //OBTENER LISTA DE CATEGORIAS:
        public Task<List<CategoriaPlatoDTO>> getList(string pSearch = "")
        {
            var list = new List<CategoriaPlatoDTO>();

            try{
                var query = (from c in _context.CATEGORIAPLATO
                             select new CategoriaPlatoDTO
                             {
                                 IDCategoria = c.IdCategoriaPlato,
                                 Nombre = c.Nombre,
                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();
                return Task.FromResult(query);
                
            }catch(Exception ex){

                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);

            }
        }


        //guardar
        public Task<ResponseCommonDTO> saveItem(CategoriaPlatoDTO pItem)
        {
            try{
                //variable
                var categoria = new CategoriaPlato();
                categoria.IdCategoriaPlato = pItem.IDCategoria;
                categoria.Nombre = pItem.Nombre;
 
                _context.CATEGORIAPLATO.Add(categoria);
                _context.SaveChanges();

                 return Task.FromResult(
                    new ResponseCommonDTO { success = true, message = "Categoria Guardado correctamente" }
                );

            }catch(Exception ex){
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO{success = false, message = "Error al crear "+ex.Message});
            }
            
        }



        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            
            try {
                var queryChk = (from c in _context.CATEGORIAPLATO
                                where c.IdCategoriaPlato == pId
                                select c).FirstOrDefault();
                if (queryChk == null)
                {
                    return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = false,
                        message = "La categoria no existe"
                    }
                    );
                }

                _context.CATEGORIAPLATO.Remove(queryChk);
                _context.SaveChanges();

                return Task.FromResult(
                    new ResponseCommonDTO
                    {
                        success = true,
                        message = "Categoria eliminado satisfactoriamente"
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
         //por id
        public Task<CategoriaPlatoDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.CATEGORIAPLATO
                             where c.IdCategoriaPlato == pId
                             select new CategoriaPlatoDTO
                             {
                                 IDCategoria = c.IdCategoriaPlato,
                                 Nombre = c.Nombre,
                                 
                             }).FirstOrDefault();
                if (query == null)
                {
                    return Task.FromResult(new CategoriaPlatoDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }

            }
            catch (Exception ex)
            {

                Console.WriteLine(ex.ToString());
                return Task.FromResult(new CategoriaPlatoDTO());

            }
        }
    }

}
