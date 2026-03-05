using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.Extensions.Configuration;
using System.Linq;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class CategoriaRepository : ICategoriaRepository
    {

        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;
        public CategoriaRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;

        }

        //OBTENER LISTA DE CATEGORIAS:
        public Task<List<CategoriaSuministroDTO>> getList(string pSearch = "")
        {
            var list = new List<CategoriaSuministroDTO>();

            try{
                var query = (from c in _context.CATEGORIASUMINISTRO
                             select new CategoriaSuministroDTO
                             {
                                 IDCategoria= c.IdCategoria,
                                 Nombre = c.Nombre,
                             }).Where(x => x.Nombre.Contains(pSearch)).ToList();
                return Task.FromResult(query);
                
            }catch(Exception ex){

                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);

            }
        }


        //guardar
        public Task<ResponseCommonDTO> saveItem(CategoriaSuministroDTO pItem)
        {
            try{
                //variable
                var categoria = new CategoriaSuministro();
                categoria.IdCategoria = pItem.IDCategoria;
                categoria.Nombre = pItem.Nombre;
 
                _context.CATEGORIASUMINISTRO.Add(categoria);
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
                var queryChk = (from c in _context.CATEGORIASUMINISTRO
                                where c.IdCategoria == pId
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

                _context.CATEGORIASUMINISTRO.Remove(queryChk);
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
        public Task<CategoriaSuministroDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.CATEGORIASUMINISTRO
                             where c.IdCategoria == pId
                             select new CategoriaSuministroDTO
                             {
                                 IDCategoria = c.IdCategoria,
                                 Nombre = c.Nombre,
                                 
                             }).FirstOrDefault();
                if (query == null)
                {
                    return Task.FromResult(new CategoriaSuministroDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }

            }
            catch (Exception ex)
            {

                Console.WriteLine(ex.ToString());
                return Task.FromResult(new CategoriaSuministroDTO());

            }
        }
    }

}
