using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/dia")]

    [ApiController]
    public class DiaController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IDiaRepository _diaRepository;
        public DiaController(IConfiguration configuration, IDiaRepository diaRepository) {
            _configuration = configuration;
            _diaRepository = diaRepository;

        }
        [Route("lista")]
        [HttpGet]
        public async Task<List<DiaDTO>> getDia(string pSearch="")
        {
            return await _diaRepository.getList(pSearch);
        }

        //guardar
         [HttpPost()]
         
        public async Task<IActionResult> saveDia(DiaDTO user){

            ResponseCommonDTO result = await _diaRepository.saveItem(user);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

    }
}