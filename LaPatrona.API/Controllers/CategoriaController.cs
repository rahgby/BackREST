using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/categoriaSuministro")]
    [ApiController]
    public class CategoriaSuministroController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly  ICategoriaRepository _categoriaRepository;
        public CategoriaSuministroController(IConfiguration configuration, ICategoriaRepository categoriaRepository) {
            _configuration = configuration;
            _categoriaRepository = categoriaRepository;

        }

        [Authorize]
        [Route("lista")]
        [HttpGet]
        public async Task<List<CategoriaSuministroDTO>> GetCategorias(string pSearch="")
        {
            return await  _categoriaRepository.getList(pSearch);
        }


        [Route("{pId:int}")]
        [HttpGet]
        [Authorize]

        public async Task<CategoriaSuministroDTO> GetCategoriaById(int pId)

        {

            return await _categoriaRepository.getById(pId);
            
        }


        //guardar
        [HttpPost()]
        [Authorize]

        public async Task<IActionResult> saveCategoria(CategoriaSuministroDTO categoria){

            ResponseCommonDTO result = await _categoriaRepository.saveItem(categoria);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

           [HttpDelete]
            [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]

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
