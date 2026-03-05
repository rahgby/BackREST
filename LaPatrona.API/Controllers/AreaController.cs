using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/area")]
    [ApiController]
    public class AreaController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IAreaRepository _areaRepository;
        public AreaController(IConfiguration configuration, IAreaRepository areaRepository)
        {
            _configuration = configuration;
            _areaRepository = areaRepository;

        }


        [Route("lista")]
        [HttpGet]
        [Authorize]

        public async Task<List<AreaDTO>> getArea(string pSearch = "")
        {
            return await _areaRepository.getList(pSearch);
        }

        [Route("lista/onlyAreas")]
        [HttpGet]
        [Authorize]

        public async Task<List<AreaDTO>> getSoloArea(string pSearch = "")
        {
            return await _areaRepository.getListSinUsuarios(pSearch);
        }

        [Route("lista/misareas/{id}")]
        [HttpGet]
        
        public async Task<List<AreaDTO>> getMisAreas(int id)
        {
            return await _areaRepository.getListMisAreas(id);
        }
        [Route("asignar/areas")]
        [HttpPost]

        public async Task<IActionResult> AsignarAreas([FromBody] AsignarAreaDTO dto)
        {
            var asignadas = await _areaRepository.AsignarAreasAsync(dto);
            return Ok(new { mensaje = "Áreas asignadas correctamente", areasAsignadas = asignadas });
        }

        [Route("eliminar/area/{idUsuario}/{idArea}")]
        [HttpDelete]
        public async Task<IActionResult> EliminarArea(int idUsuario, int idArea)
        {
            var eliminado = await _areaRepository.EliminarAreaAsync(idUsuario, idArea);
            if (!eliminado)
                return NotFound(new { mensaje = "No se encontro area a eliminar" });

            return Ok(new { mensaje = "Área eliminada correctamente" });
        }










        [Route("usuarios/{id}")]
        [HttpGet]
        [Authorize]

        public async Task<AreaDTO> getUsuariosporArea(int id)
        {
            return await _areaRepository.getAreaConUsuarios(id);
        }



        //guardar
        [HttpPost()]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.SuperAdmin}")]

        public async Task<IActionResult> saveArea(AreaDTO user)
        {

            ResponseCommonDTO result = await _areaRepository.saveItem(user);
            if (!result.success)
            {
                return BadRequest(result);
            }
            else
            {
                return Ok(result);
            }
        }

        [HttpDelete("eliminar/{id}")]
        [HttpDelete()]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.SuperAdmin}")]
        public async Task<IActionResult> DeleteArea([FromRoute] int id) //routeparam
        {

            ResponseCommonDTO result = await _areaRepository.deleteItem(id);
            if (!result.success)
            {
                return BadRequest(result);
            }
            else
            {
                return Ok(result);
            }
        }



    }

}