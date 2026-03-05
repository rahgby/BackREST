using System.Text.Json;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/plato")]
    [ApiController]
    public class PlatoController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IPlatoRepository _platoRepository;
        public PlatoController(IConfiguration configuration, IPlatoRepository platoRepository) {
            _configuration = configuration;
            _platoRepository = platoRepository;

        }





        [Authorize]
        [Route("lista")]
        [HttpGet]
        public async Task<List<PlatoDTO>> GetPlato(string pSearch="")
        {
            return await _platoRepository.getList(pSearch);
        }

        
        [Route("lista/porCategoria")]
        [HttpGet]
        public async Task<IActionResult> GetPlatoPorCategoria(  [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] string pSearch = "",
            [FromQuery] int idCategoria = 0)
        {
          
            try
            {
               
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var (platos, totalCount) = await _platoRepository.GetPlatosList(
                    pageNumber,
                    pageSize,
                    pSearch, idCategoria
                    );


                return Ok(new
                {
                    data = platos,
                    pageNumber,
                    pageSize,
                    totalCount,
                    totalPages = (int)Math.Ceiling((double)totalCount / pageSize)
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener : {ex.Message}"
                });
                
            }

        }



        [Authorize]
        [Route("allPlatos")]
        [HttpGet]

        public async Task<List<PlatoDTO>> GetAllPlatos(string pSearch="")
        {
            return await _platoRepository.getAllList(pSearch);
        }


        //buscarPorId
        [Authorize]
        [Route("{pId:int}")]
        [HttpGet]
        public async Task<PlatoDTO> GetPlatoById(int pId)

        {
            return await _platoRepository.getById(pId);
            
        }


       
         [HttpPost()]
        public async Task<IActionResult> GuardarPlato(PlatoDTO plato){

            ResponseCommonDTO result = await _platoRepository.saveItem(plato);
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }
        
        
      [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        [HttpPut()]
         public async Task<IActionResult> ActualizarUsuario(PlatoDTO plato){

            ResponseCommonDTO result = await _platoRepository.updateItem(plato);
            
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }

        [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        [HttpPut("addAdicional")]
         public async Task<IActionResult> AgregarAdicionales(int idPlato, List<int> idAdicionales){

            ResponseCommonDTO result = await _platoRepository.addAdicionales(idPlato, idAdicionales);
            
            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }     
        }
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        [HttpDelete]
        public async Task<IActionResult> EliminarPlato(int id)
        {
            ResponseCommonDTO result = await _platoRepository.deleteItem(id);

            if(!result.success){
                return BadRequest(result);
            }
            else{
                return Ok(result);
            }  
        }

[Authorize]
[HttpGet("verificarStock")]
public async Task<IActionResult> VerificarStock(int idPlato, int cantidad)
{
    ResponseCommonDTO result = await _platoRepository.verificarStock(idPlato, cantidad);
    
    if(!result.success){
        return BadRequest(result);
    }
    else{
        return Ok(result);
    }     
}
        
    }
}
