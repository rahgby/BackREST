using LaPatronaWeb.Aplication.Core.Helpers;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/roles")]
    [ApiController]
    public class RolController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IRolRepository _rolRepository;
        public RolController(IConfiguration configuration, IRolRepository rolRepository) {
            _configuration = configuration;
            _rolRepository = rolRepository;

        }

        //obtener lista
        [Route("lista")]
        [HttpGet]
        
        public async Task<List<RolDTO>> getRol(string pSearch="")
        
        {


            return await _rolRepository.getList(pSearch);
            
        }

        //guardar
         [HttpPost()]
           [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> saveRol(RolDTO user){

            ResponseCommonDTO result = await _rolRepository.saveItem(user);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }
        
       
        





        


    }
}
