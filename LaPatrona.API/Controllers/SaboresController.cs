using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/sabores")]
    [ApiController]
    public class SaboresController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly ISaboresRepository _saboresRepository;
        public SaboresController(IConfiguration configuration, ISaboresRepository saboresRepository) {
            _configuration = configuration;
            _saboresRepository = saboresRepository;

        }
        [Route("lista")]
        
        [HttpGet]
        public async Task<List<SaboresDTO>> getSabor(string pSearch="")
        {
            return await _saboresRepository.getList(pSearch);
        }

        //guardar
         [HttpPost()]
        public async Task<IActionResult> saveSabor(SaboresDTO user){

            ResponseCommonDTO result = await _saboresRepository.saveItem(user);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     

        }

             [HttpPut()]
        [Authorize(Roles = $"{Roles.Administrador}")]
         public async Task<IActionResult> ActualizarSabor(SaboresDTO sabor){

            ResponseCommonDTO result = await _saboresRepository.updateItem(sabor);
            
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

        [HttpPatch("reactivar/{id}")]
[Authorize(Roles = $"{Roles.Administrador}")]
public async Task<IActionResult> ReactivarSabor(int id)
{
    ResponseCommonDTO result = await _saboresRepository.reactivateItem(id);

    if (!result.success)
    {
        return BadRequest(result);
    }
    else
    {
        return Ok(result);
    }
}

        [HttpDelete]
        [Authorize(Roles = $"{Roles.Administrador}")]
        public async Task<IActionResult> EliminarSabor(int id)
        {
            ResponseCommonDTO result = await _saboresRepository.deleteItem(id);

            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }  
        }

    }
}