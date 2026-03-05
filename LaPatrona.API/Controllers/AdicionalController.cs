using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/adicional")]
    [ApiController]
    public class AdicionalController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IAdicionalRepository _adicionalRepository;
        public AdicionalController(IConfiguration configuration, IAdicionalRepository adicionalRepository)
        {
            _configuration = configuration;
            _adicionalRepository = adicionalRepository;

        }

        [Route("allAdicional")]
        [Authorize]
        [HttpGet]
        public async Task<List<AdicionalDTO>> getAllAdicional(string pSearch = "")
        {
            return await _adicionalRepository.getAllList(pSearch);
        }
        


         [Route("lista")]
        [HttpGet]
        [Authorize]

        public async Task<List<AdicionalDTO>> getAdicional(string pSearch = "")
        {
            return await _adicionalRepository.getList(pSearch);
        }


        //guardar
        [HttpPost()]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.SuperAdmin}")]
        public async Task<IActionResult> saveAdicional(AdicionalDTO user)
        {

            ResponseCommonDTO result = await _adicionalRepository.saveItem(user);
            if (!result.success)
            {
                return BadRequest(result);
            }
            else
            {
                return Ok(result);
            }
        }


        [HttpPut()]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.SuperAdmin}")]
         public async Task<IActionResult> ActualizarAdicional(AdicionalDTO adicional){

            ResponseCommonDTO result = await _adicionalRepository.updateItem(adicional);
            
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

        [HttpDelete]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.SuperAdmin}")]
        public async Task<IActionResult> EliminarAdicional(int id)
        {
            ResponseCommonDTO result = await _adicionalRepository.deleteItem(id);

            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }  
        }


    }
}