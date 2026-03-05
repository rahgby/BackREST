using System.Security.Claims;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LaPatrona.API.Controllers
{
    [Route("api/mesa")]
    [ApiController]
    public class MesaController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IMesaRepository _mesaRepository;

        public MesaController(IConfiguration configuration, IMesaRepository mesaRepository)
        {
            _configuration = configuration;
            _mesaRepository = mesaRepository;
        }
[HttpGet("para-edicion")]
[Authorize]
public async Task<IActionResult> GetMesasParaEdicion([FromQuery] int idUsuario)
{
    try
    {
        if (idUsuario == 0)
        {
            return Unauthorized(new ResponseCommonDTO
            {
                success = false,
                message = "Usuario no identificado"
            });
        }

        var mesas = await _mesaRepository.GetMesasParaEdicion(idUsuario);
        
        return Ok(new
        {
            success = true,
            data = mesas,
            totalCount = mesas.Count
        });
    }
    catch (Exception ex)
    {
        return BadRequest(new ResponseCommonDTO
        {
            success = false,
            message = $"Error al obtener mesas: {ex.Message}"
        });
    }
}
        [Route("lista")]
        [Authorize]
        [HttpGet]
        public async Task<List<MesaDTO>> GetMesas(string pSearch = "")
        {
            return await _mesaRepository.getList(pSearch);
        }


        [Route("lista/porArea")]
        [HttpGet]
        public async Task<IActionResult> GetMesasPorArea(
            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] string pSearch = "",
            [FromQuery] string area = ""

        )
        {
            try
            {
                var idUsuario = int.Parse(
                User.FindFirst("idUsuario")!.Value
                );

                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var (mesas, totalCount) = await _mesaRepository.GetMesasList(
                    idUsuario,
                    pageNumber,
                    pageSize,
                    pSearch, area
                    );


                return Ok(new
                {
                    data = mesas,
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

        [Route("allMesas")]
        [HttpGet]
        [Authorize]
        public async Task<List<MesaDTO>> AllMesas(string pSearch = "")
        {
            return await _mesaRepository.AllMesas(pSearch);
        }

        [Route("mapa-operativo")]
        [HttpGet]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GetMapaOperativo()
        {
            try
            {

                var mapaCompleto = await _mesaRepository.GetMapaGlobalCaja();

                return Ok(new ResponseCommonDTO
                {
                    success = true,
                    message = "Mapa cargado exitosamente.",
                    data = mapaCompleto
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener el mapa: {ex.Message}"
                });
            }
        }






        [Route("{pId:int}")]
        [HttpGet]
        [Authorize]
        public async Task<MesaDTO> GetMesaById(int pId)
        {
            return await _mesaRepository.getById(pId);
        }

        [HttpPost]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> SaveMesa(MesaDTO mesa)
        {
            var result = await _mesaRepository.saveItem(mesa);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }


        [HttpPost("UnirMesas")]
        [Authorize]
        public async Task<IActionResult> UnirMesas([FromBody] UnirMesasDTO input)
        {
            if (input == null || input.IdsMesasAUnir == null || !input.IdsMesasAUnir.Any())
            {
                return BadRequest(new ResponseCommonDTO { success = false, message = "Datos inválidos para la unión." });
            }

            var result = await _mesaRepository.UnirMesas(input);

            if (!result.success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        [HttpPost("DividirMesas")]
        [Authorize] 
        public async Task<IActionResult> DividirMesas([FromBody] DividirMesasDTO input)
        {
            if (input == null || input.IdMesaPrincipal <= 0)
            {
                return BadRequest(new ResponseCommonDTO { success = false, message = "Debe indicar la mesa principal a dividir." });
            }

            var result = await _mesaRepository.DividirMesas(input);

            if (!result.success)
            {

                return BadRequest(result);
            }
            return Ok(result);
        }


        [HttpPut]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> UpdateMesa(MesaDTO mesa)
        {
            var result = await _mesaRepository.updateItem(mesa);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = Roles.Administrador)]
        public async Task<IActionResult> DeleteMesa(int id)
        {
            var result = await _mesaRepository.deleteItem(id);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }


        [Route("disponibles")]
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetMesasDisponibles([FromQuery] int? idUsuario)
        {
            var mesas = await _mesaRepository.GetMesasDisponibles(idUsuario);
            return Ok(mesas);
        }
    }
}