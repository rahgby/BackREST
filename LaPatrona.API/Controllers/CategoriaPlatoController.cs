using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/categoriaPlato")]
    [ApiController]
    public class CategoriaPlatoController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly  ICategoriaPlatoRepository _categoriaRepository;
        public CategoriaPlatoController(IConfiguration configuration, ICategoriaPlatoRepository categoriaRepository) {
            _configuration = configuration;
            _categoriaRepository = categoriaRepository;

        }

        //obtener lista
        [Route("lista")]
        [HttpGet]
        [Authorize]

        public async Task<List<CategoriaPlatoDTO>> GetCategorias(string pSearch="")
        {
            return await  _categoriaRepository.getList(pSearch);
        }


        [Route("{pId:int}")]
        [HttpGet]
        [Authorize]

        [Authorize]

        public async Task<CategoriaPlatoDTO> GetCategoriaById(int pId)

        {

            return await _categoriaRepository.getById(pId);
            
        }


        //guardar
        [HttpPost()]
        [Authorize]

        public async Task<IActionResult> saveCategoria(CategoriaPlatoDTO categoria){

            ResponseCommonDTO result = await _categoriaRepository.saveItem(categoria);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

           [HttpDelete]
           [Authorize]

        public async Task<IActionResult> EliminarCategoria(int id)
        {
            ResponseCommonDTO result = await _categoriaRepository.deleteItem(id);

            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }  
        }


        
    

    }
}