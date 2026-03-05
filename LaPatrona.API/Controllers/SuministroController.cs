using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/suministro")]
    [ApiController]
    public class SuministroController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly  ISuministroRepository _suministroRepository;
        public SuministroController(IConfiguration configuration, ISuministroRepository suministroRepository) {
            _configuration = configuration;
            _suministroRepository = suministroRepository;

        }

        [Authorize(Roles = Roles.Administrador)]
        [Route("lista")]
        [HttpGet]
        public async Task<List<SuministroDTO>> GetSuministro(string pSearch="")
        {
            return await  _suministroRepository.getList(pSearch);
        }


        [Authorize(Roles = Roles.Administrador)]
        [Route("allSuministros")]
        [HttpGet]
        public async Task<List<SuministroDTO>> AllSuministro(string pSearch="")
        {
            return await  _suministroRepository.AllSuministros(pSearch);
        }

        [Authorize(Roles = Roles.Administrador)]
        [Route("{pId:int}")]
        [HttpGet]
        public async Task<SuministroDTO> GetSuministroById(int pId)

        {

            return await _suministroRepository.getById(pId);
            
        }


        [Authorize(Roles = Roles.Administrador)]
        [HttpPost()]
        public async Task<IActionResult> SaveSuministro(SuministroDTO suministro){

            ResponseCommonDTO result = await _suministroRepository.saveItem(suministro);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

       [Authorize(Roles = Roles.Administrador)]
        [HttpPut()]
         public async Task<IActionResult> UpdateSuministro(SuministroDTO suministro){

            ResponseCommonDTO result = await _suministroRepository.updateItem(suministro);
            
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }
        [Authorize(Roles = Roles.Administrador)]
        [HttpDelete]
        public async Task<IActionResult> DeteleSuministro(int id)
        {
            ResponseCommonDTO result = await _suministroRepository.deleteItem(id);

            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }  
        }

   

    }
}
