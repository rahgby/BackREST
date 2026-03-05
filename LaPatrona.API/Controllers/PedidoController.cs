using System.Text.Json;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.DTO;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using LaPatrona.API.Controllers.Hubs;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using LaPatrona.API.Servces;
using System.Text;

namespace LaPatrona.API.Controllers
{
    [Route("api/pedido")]
    [ApiController]
    public class PedidoController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly IPedidoRepository _pedidoRepository;
        private readonly SseService _sseService;
        private readonly ICajaRepository _cajaRepository;

        public PedidoController(IConfiguration configuration, ICajaRepository cajaRepository, IPedidoRepository pedidoRepository, SseService sseService)
        {
            _configuration = configuration;
            _cajaRepository = cajaRepository;
            _pedidoRepository = pedidoRepository;
            _sseService = sseService;
        }



        [Route("lista")]
        [HttpGet]
        [Authorize]
        public async Task<ActionResult<List<PedidoDTO>>> GetPedidos(string pSearch = "")
        {
            return await _pedidoRepository.GetList(pSearch);
        }

        [HttpGet("mis-mesas")]
        [Authorize]
        public async Task<IActionResult> GetMisMesas(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string search = "") // <--- Recibimos el parámetro
        {
            try
            {
  
                var idUsuario = int.Parse(User.FindFirst("idUsuario")!.Value);
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;

                var (mesas, totalCount) = await _pedidoRepository.GetMisMesasResumen(
                    idUsuario,
                    pageNumber,
                    pageSize,
                    search 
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
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("mesa/{idMesa}/por-cobrar")]
        [Authorize]
        public async Task<ActionResult<ResumenCuentaDTO>> GetPedidosPorMesa(int idMesa)
        {
            try
            {

                var resumen = await _pedidoRepository.GetResumenPorMesa(idMesa);

                if (resumen == null)
                {
                    return Ok(new { message = "La mesa no tiene pedidos pendientes de cobro." });
                }

                return Ok(resumen);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error obteniendo cuenta de mesa: {ex.Message}");
            }
        }


        [HttpGet("{id}")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PedidoDTO))]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetPedidoById(int id)
        {
            try
            {
                var pedido = await _pedidoRepository.GetPedidoById(id);

                if (pedido == null)
                {
                    return NotFound(new ResponseCommonDTO
                    {
                        success = false,
                        message = $"Pedido con ID {id} no encontrado"
                    });
                }

                return Ok(pedido);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener el pedido: {ex.Message}"
                });
            }
        }
        [HttpPost("GuardarPedido")]
        [Authorize]
        public async Task<IActionResult> GuardarPedido([FromBody] PedidoDTO pedido)
        {
            var claimValue = User.FindFirst("idUsuario")?.Value;
            if (string.IsNullOrEmpty(claimValue)) return Unauthorized();
            int idUsuarioInt = int.Parse(claimValue);

            string ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP_DESCONOCIDA";

            if (string.IsNullOrEmpty(claimValue) || !int.TryParse(claimValue, out int idUsuario))
            {
                return Unauthorized("No se pudo identificar al usuario o el ID no es válido.");
            }

            pedido.IDUsuario = idUsuario;
            var result = await _pedidoRepository.SavePedido(pedido, idUsuarioInt , ipOrigen);

            if (!result.success)
            {
                Console.WriteLine($"❌ [PEDIDO-ERROR] Error al guardar pedido: {result.message}");
                return BadRequest(result);
            }

            if (result.data is not null)
            {
                var _usuario = result.data.GetType().GetProperty("usuario")?.GetValue(result.data)!;
                Console.WriteLine($"👤 [PEDIDO-USUARIO] Usuario del pedido: {_usuario}");

                // Debes extraer el ID del resultado de tu repository
                var _pedidoId = result.data.GetType().GetProperty("idPedido")?.GetValue(result.data);

                var payload = new
                {
                    tipo = "nuevo-pedido",
                    mensaje = "Nuevo pedido creado de " + _usuario,
                    usuario = _usuario,
                    pedidoId = _pedidoId,
                    estado = "ENVIADO"
                };


                Console.WriteLine($"📢 [NOTIFICACIÓN] Notificando a administradores del nuevo pedido");

                var rolesAVisar = new List<string> { "Administrador", "Cocina" };

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "COCTELES"))
                {
                    rolesAVisar.Add("Cocteles");
                    Console.WriteLine("🍹 [NOTIFICACIÓN] Añadiendo a Coctelería");
                }

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "POSTRES"))
                {
                    rolesAVisar.Add("Postres");
                    Console.WriteLine("🍰 [NOTIFICACIÓN] Añadiendo a Postres");
                }

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "CREPES"))
                {
                    rolesAVisar.Add("Crepes");
                    Console.WriteLine("🥞 [NOTIFICACIÓN] Añadiendo a Crepes");
                }

                if (
                    await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "PIZZA Y HELADO"))
                {
                    rolesAVisar.Add("Pizza y Helado");
                    Console.WriteLine("🍕🍦 [NOTIFICACIÓN] Añadiendo a Pizza y Helado");
                }

                var jsonPayload = JsonSerializer.Serialize(payload);
                string idUsuarioActual = User.FindFirst("idUsuario")?.Value;
                await _sseService.SendToUniqueRolesAsync(rolesAVisar, jsonPayload, idUsuarioActual);

                Console.WriteLine($"✅ [PEDIDO-FIN] Notificación única enviada a: {string.Join(", ", rolesAVisar.Distinct())}");
            }
            else
            {
                Console.WriteLine($"⚠️ [PEDIDO] No hay data para notificar");
            }

            Console.WriteLine($"✅ [PEDIDO-FIN] Proceso de notificación completado");

            return Ok(result);
        }

        [HttpPost("GuardarDelivery")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> GuardarDelivery([FromBody] DeliveryPagadoRequestDTO input)
        {
            var claimValue = User.FindFirst("idUsuario")?.Value;
            
            if (string.IsNullOrEmpty(claimValue) || !int.TryParse(claimValue, out int idUsuario))
            {
                return Unauthorized("No se pudo identificar al usuario o el ID no es válido.");
            }

             if (string.IsNullOrEmpty(claimValue)) return Unauthorized();
            int idUsuarioInt = int.Parse(claimValue);
            string ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP_DESCONOCIDA";
            input.Pedido.IDUsuario = idUsuario;

            var result = await _pedidoRepository.CrearDelivery(input);

            if (!result.success)
            {
                Console.WriteLine($"❌ [DELIVERY-ERROR] Error al guardar delivery: {result.message}");
                return BadRequest(result);
            }

            if (result.data is not null)
            {

                var _usuario = User.FindFirst("nombre")?.Value ??
                               User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value ??
                               "Cajero";

                var _pedidoId = result.data.GetType().GetProperty("idPedido")?.GetValue(result.data);

                var payload = new
                {
                    tipo = "nuevo-pedido",
                    mensaje = "Nuevo Delivery cobrado por " + _usuario,
                    usuario = _usuario,
                    pedidoId = _pedidoId,
                    estado = "ENVIADO",
                    isDelivery = true
                };

                Console.WriteLine($"📢 [NOTIFICACIÓN] Notificando a administradores del nuevo delivery");

                var rolesAVisar = new List<string> { "Administrador", "Cocina" };


                if (await _pedidoRepository.PedidoContieneCategoriaAsync(input.Pedido, "COCTELES"))
                {
                    rolesAVisar.Add("Cocteles");
                    Console.WriteLine("🍹 [NOTIFICACIÓN] Añadiendo a Coctelería");
                }

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(input.Pedido, "POSTRES"))
                {
                    rolesAVisar.Add("Postres");
                    Console.WriteLine("🍰 [NOTIFICACIÓN] Añadiendo a Postres");
                }

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(input.Pedido, "CREPES"))
                {
                    rolesAVisar.Add("Crepes");
                    Console.WriteLine("🥞 [NOTIFICACIÓN] Añadiendo a Crepes");
                }

                if (await _pedidoRepository.PedidoContieneCategoriaAsync(input.Pedido, "PIZZA Y HELADO"))
                {
                    rolesAVisar.Add("Pizza y Helado");
                    Console.WriteLine("🍕🍦 [NOTIFICACIÓN] Añadiendo a Pizza y Helado");
                }

                var jsonPayload = JsonSerializer.Serialize(payload);
                string idUsuarioActual = User.FindFirst("idUsuario")?.Value;

                // 5. Disparo del SSE a los roles
                await _sseService.SendToUniqueRolesAsync(rolesAVisar, jsonPayload, idUsuarioActual);

                Console.WriteLine($"✅ [DELIVERY-FIN] Notificación única enviada a: {string.Join(", ", rolesAVisar.Distinct())}");
            }
            else
            {
                Console.WriteLine($"⚠️ [DELIVERY] No hay data para notificar");
            }

            Console.WriteLine($"✅ [DELIVERY-FIN] Proceso de notificación completado");

            return Ok(result);
        }

        [HttpDelete]
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> EliminarPedido(int id)
        {
            ResponseCommonDTO result = await _pedidoRepository.deleteItem(id);

            if (!result.success)
            {
                return BadRequest(result);
            }
            else
            {
                return Ok(result);
            }
        }

        [HttpPut("con-solicitud")]
        [Authorize]
        public async Task<IActionResult> ActualizarPedidoConSolicitud([FromBody] PedidoDTO pedido)
        {
            try
            {
                var rol = User.FindFirst(ClaimTypes.Role)?.Value;
                if (rol?.ToLower() == "administrador")
                {
                    var idUsuarioAccion = User.FindFirst("idUsuario")?.Value;
                    var result = await _pedidoRepository.UpdatePedidoCompleto(pedido);

                    if (result.success && result.data is not null)
                    {
          
                        var dataProps = result.data.GetType();
                        var idMozoPropietario = dataProps.GetProperty("idUsuarioPropietario")?.GetValue(result.data)?.ToString();


                        var payload = new
                        {
                            tipo = "PEDIDO_EDITADO",
                            mensaje = $"El Administrador ha editado el pedido #{pedido.IDPedido}",
                            pedidoId = pedido.IDPedido,
                            monto = pedido.Monto, // Monto actualizado tras la edición
                            estado = pedido.EstadoPedido.ToUpper()
                        };
                        var jsonPayload = JsonSerializer.Serialize(payload);

                        var rolesAVisar = new List<string> { "Administrador", "Caja", "Cocina" };


                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "COCTELES"))
                        {
                            rolesAVisar.Add("Cocteles");
                        }


                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "POSTRES"))
                        {
                            rolesAVisar.Add("Postres");
                        }


                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "CREPES"))
                        {
                            rolesAVisar.Add("Crepes");
                        }


                        if (
                            await _pedidoRepository.PedidoContieneCategoriaAsync(pedido, "PIZZA Y HELADO"))
                        {
                            rolesAVisar.Add("Pizza y Helado");
                        }
                        await _sseService.SendToUniqueRolesAsync(rolesAVisar.Distinct().ToList(), jsonPayload, idUsuarioAccion);


                        if (!string.IsNullOrEmpty(idMozoPropietario) && idMozoPropietario != idUsuarioAccion)
                        {
                            await _sseService.SendEventAsync(idMozoPropietario, jsonPayload);
                            Console.WriteLine($"📱 [NOTIFICACIÓN] Edición informada al mozo propietario: {idMozoPropietario}");
                        }

                        return Ok(result);
                    }

                    return BadRequest(result);
                }
               
        return BadRequest(new ResponseCommonDTO
        {
            success = false,
            message = "Solo los administradores pueden realizar esta acción"
        });
               
              
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error: {ex.Message}"
                });
            }
        }



        [HttpPost("detalle")]
        [Authorize]
        public async Task<IActionResult> AgregarDetallePedido([FromBody] DetallePedidoDTO detalle)
        {
            var result = await _pedidoRepository.AddDetallePedido(detalle);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("detalle")]
        [Authorize]
        public async Task<IActionResult> ActualizarDetallePedido([FromBody] DetallePedidoDTO detalle)
        {
            var result = await _pedidoRepository.UpdateDetallePedido(detalle);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("detalle/{idDetalle}")]
        [Authorize]
        public async Task<IActionResult> EliminarDetallePedido(int idDetalle)
        {
            var result = await _pedidoRepository.RemoveDetallePedido(idDetalle);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpPost("detalle/adicional")]
        [Authorize]
        public async Task<IActionResult> AgregarDetallePedidoAdicional([FromBody] DetallePedidoAdicionalDTO detalleAdicional)
        {
            var result = await _pedidoRepository.AddDetallePedidoAdicional(detalleAdicional);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("detalle/adicional")]
        [Authorize]
        public async Task<IActionResult> ActualizarDetallePedidoAdicional([FromBody] DetallePedidoAdicionalDTO detalleAdicional)
        {
            var result = await _pedidoRepository.UpdateDetallePedidoAdicional(detalleAdicional);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpDelete("detalle/adicional/{idDetalleAdicional}")]
        [Authorize]
        public async Task<IActionResult> EliminarDetallePedidoAdicional(int idDetalleAdicional)
        {
            var result = await _pedidoRepository.RemoveDetallePedidoAdicional(idDetalleAdicional);
            return result.success ? Ok(result) : BadRequest(result);
        }

        [HttpPut("ultimamodificacion/{idPedido}")]
        [Authorize]
        public async Task<IActionResult> ActualizarUltimaModificacion(int idPedido, [FromBody] DateTime ultimaModificacion)
        {
            ResponseCommonDTO result = await _pedidoRepository.ActualizarUltimaModificacion(idPedido, ultimaModificacion);
            if (!result.success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        [HttpGet("adicionales/{idPlato}")]
        [Authorize(Roles = $"{Roles.Administrador},{Roles.Caja},{Roles.SuperAdmin}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<DetalleAdicionalPlatoDTO>))]
        public async Task<IActionResult> GetAdicionalesByPlato(int idPlato)
        {
            var adicionales = await _pedidoRepository.GetAdicionalesByPlato(idPlato);
            return Ok(adicionales);
        }

        [HttpPatch("{idPedido}/estado")]
        [Authorize]
        public async Task<IActionResult> ActualizarEstadoPedido(int idPedido, [FromBody] string nuevoEstado)

        {
            var idUsuarioAccion = User.FindFirst("idUsuario")?.Value;
            if (string.IsNullOrEmpty(idUsuarioAccion)) return Unauthorized();
            int idUsuarioInt = int.Parse(idUsuarioAccion);

            string ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP_DESCONOCIDA";
            var result = await _pedidoRepository.PatchEstadoPedido(idPedido, nuevoEstado, idUsuarioInt, ipOrigen);

            if (!result.success)
                return BadRequest(result);

            if (result.data is not null)
            {

                var dataProps = result.data.GetType();
                var idMozoPropietario = dataProps.GetProperty("idUsuario")?.GetValue(result.data)?.ToString();
                var isDelivery = (bool)(dataProps.GetProperty("isDelivery")?.GetValue(result.data) ?? false);


                var pedidoDto = dataProps.GetProperty("pedido")?.GetValue(result.data) as PedidoDTO;

                string estadoUpper = nuevoEstado.ToUpper();

                // 2. Preparar el Payload para SSE
                var payload = new
                {
                    tipo = "ESTADO_CAMBIADO",
                    mensaje = result.message,
                    pedidoId = idPedido,
                    estado = estadoUpper,
                    isDelivery = isDelivery
                };
                var jsonPayload = JsonSerializer.Serialize(payload);


                var rolesAVisar = new List<string> { "Administrador" };


                if (estadoUpper == "ENTREGADO" || estadoUpper == "ABONADO" || estadoUpper == "CANCELADO")
                {
                    rolesAVisar.Add("Caja");
                }


                if (estadoUpper == "ENVIADO" || estadoUpper == "ENTREGADO" || estadoUpper == "CANCELADO")
                {
                    rolesAVisar.Add("Cocina"); // Cocina recibe todos los cambios operativos

                    if (pedidoDto != null)
                    {
                        // Potencia de categorías: Solo notifica si el pedido tiene ítems de esa área
                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "COCTELES"))
                        {
                            rolesAVisar.Add("Cocteles");
                        }

                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "POSTRES"))
                        {
                            rolesAVisar.Add("Postres");
                        }

                        if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "CREPES"))
                        {
                            rolesAVisar.Add("Crepes");
                        }

                        // 🍕🍦 Pizza y Helado (NUEVO - Lógica unificada)
                        if (
                            await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "PIZZA Y HELADO"))
                        {
                            rolesAVisar.Add("Pizza y Helado");
                        }
                    }
                }

                // 4. Envío masivo a Roles involucrados
                await _sseService.SendToUniqueRolesAsync(rolesAVisar.Distinct().ToList(), jsonPayload, idUsuarioAccion);

                // 5. Envío directo al Mozo Propietario (si el cambio lo hizo otro usuario)
                if (!string.IsNullOrEmpty(idMozoPropietario) && idMozoPropietario != idUsuarioAccion)
                {
                    await _sseService.SendEventAsync(idMozoPropietario, jsonPayload);
                }

                Console.WriteLine($"✅ Notificación de estado '{estadoUpper}' enviada exitosamente.");
            }

            return Ok(result);
        }


        [HttpPatch("{idPedido}/cancelar")] // Endpoint específico
          [Authorize(Roles = $"{Roles.Administrador}, {Roles.SuperAdmin}")]
        public async Task<IActionResult> CancelarPedido(int idPedido, [FromBody] string nuevoEstado)
        {

            if (nuevoEstado != "CANCELADO")
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = "Este endpoint es exclusivo para cancelar. Envíe 'CANCELADO'."
                });
            }
            var idUsuarioAccion = User.FindFirst("idUsuario")?.Value;
            if (string.IsNullOrEmpty(idUsuarioAccion)) return Unauthorized();
            int idUsuarioInt = int.Parse(idUsuarioAccion);

            string ipOrigen = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "IP_DESCONOCIDA";
            var result = await _pedidoRepository.PatchCancelarPedido(idPedido, nuevoEstado, idUsuarioInt, ipOrigen);

            if (!result.success)
                return BadRequest(result);

            if (result.data is not null)
            {
                var dataProps = result.data.GetType();
                var idMozoPropietario = dataProps.GetProperty("idUsuario")?.GetValue(result.data)?.ToString();
                var isDelivery = (bool)(dataProps.GetProperty("isDelivery")?.GetValue(result.data) ?? false);
                var pedidoDto = dataProps.GetProperty("pedido")?.GetValue(result.data) as PedidoDTO;
                var payload = new
                {
                    tipo = "PEDIDO_CANCELADO",
                    mensaje = $"⛔ {result.message}",
                    pedidoId = idPedido,
                    estado = "CANCELADO",
                    isDelivery = isDelivery
                };
                var jsonPayload = JsonSerializer.Serialize(payload);
                var rolesAVisar = new List<string> { "Administrador", "Caja", "Cocina" };

                if (pedidoDto != null)
                {
                    if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "COCTELES"))
                    {
                        rolesAVisar.Add("Cocteles"); // Avisar a la barra
                    }

                    if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "POSTRES"))
                    {
                        rolesAVisar.Add("Postres");
                    }

                    if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "CREPES"))
                    {
                        rolesAVisar.Add("Crepes");
                    }

                    if (await _pedidoRepository.PedidoContieneCategoriaAsync(pedidoDto, "PIZZA Y HELADO"))
                    {
                        rolesAVisar.Add("Pizza y Helado");
                    }
                }
                await _sseService.SendToUniqueRolesAsync(rolesAVisar.Distinct().ToList(), jsonPayload, idUsuarioAccion);

                if (!string.IsNullOrEmpty(idMozoPropietario) && idMozoPropietario != idUsuarioAccion)
                {
                    await _sseService.SendEventAsync(idMozoPropietario, jsonPayload);
                }

                Console.WriteLine($"⛔ Notificación de CANCELACIÓN ID: {idPedido} enviada a {string.Join(", ", rolesAVisar)}.");
            }

            return Ok(result);
        }



        [HttpGet("usuario/{idUsuario}")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<PedidoDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPedidosByUsuario(int idUsuario)
        {
            try
            {
                var pedidos = await _pedidoRepository.GetPedidosByUsuario(idUsuario);
                return Ok(pedidos);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener pedidos por usuario: {ex.Message}"
                });
            }
        }

        [HttpGet("sabores/{idPlato}")]

        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<SaboresDTO>))]
        public async Task<IActionResult> GetSaboresByPlato(int idPlato)
        {
            var sabores = await _pedidoRepository.GetSaboresByPlato(idPlato);
            return Ok(sabores);
        }

        [HttpGet("tipos-papas")]
        [Authorize]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<string>))]
        public async Task<IActionResult> GetTiposPapasDisponibles()
        {
            var tiposPapas = await _pedidoRepository.GetTiposPapasDisponibles();
            return Ok(tiposPapas);
        }

        [HttpPut("completo")]
        [Authorize]
        public async Task<IActionResult> ActualizarPedidoCompleto([FromBody] PedidoDTO pedidoDto)
        {
            try
            {
                var result = await _pedidoRepository.UpdatePedidoCompleto(pedidoDto);
                return result.success ? Ok(result) : BadRequest(result);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al actualizar el pedido completo: {ex.Message}"
                });
            }
        }

        [HttpGet("postres/caja-actual")]
        [Authorize(Roles = $"{Roles.Postres},Administrador")] // Sugerencia: permite que Admin también lo vea
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPedidosPostresEnCajaActual(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string search = "",
    [FromQuery] string estado = "",
    [FromQuery] string orderBy = ""
)
        {
            try
            {
                // 1. Normalizar parámetros básicos
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;

                // 2. Verificar caja abierta
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();
                if (cajaAbierta == null)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "No hay cajas abiertas actualmente"
                    });
                }

                // 3. Obtener datos con la nueva firma (Tuple)
                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosPostresEnCajaActual(
                    pageNumber,
                    pageSize,
                    search,
                    estado,
                    orderBy
                );

                // 4. Retornar la estructura unificada que espera Angular
                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos de postres: {ex.Message}"
                });
            }
        }

        [HttpGet("cocteles/caja-actual")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPedidosCoctelesEnCajaActual(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string search = "",
    [FromQuery] string estado = "",
    [FromQuery] string orderBy = ""
)
        {
            try
            {
                // 1. Validación de parámetros básicos
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;

                // 2. Verificar si hay caja abierta (Regla de negocio)
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();
                if (cajaAbierta == null)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "No hay cajas abiertas actualmente"
                    });
                }

                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosCoctelesEnCajaActual(
                    pageNumber,
                    pageSize,
                    search,
                    estado,
                    orderBy
                );

                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos de cócteles: {ex.Message}"
                });
            }
        }

        [Route("cocina")]
        [HttpGet]
        public async Task<ActionResult<List<PedidoDTO>>> GetListCocina(string pSearch = "")
        {
            try
            {
                // Verificar si hay caja abierta
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();
                if (cajaAbierta == null)
                {
                    return Ok(new List<PedidoDTO>()); // Retorna lista vacía si no hay caja abierta
                }

                // Llama al método específico para cocina
                var pedidosCocina = await _pedidoRepository.GetListCocina(pSearch);

                // Verificar que cada pedido tenga detalles cargados
                foreach (var pedido in pedidosCocina)
                {
                    if (pedido.DetallePedido == null || !pedido.DetallePedido.Any())
                    {
                        Console.WriteLine($"⚠️ Pedido {pedido.IDPedido} no tiene detalles cargados");
                    }
                }

                return Ok(pedidosCocina);
            }
            catch (Exception ex)
            {
                return BadRequest(new ResponseCommonDTO
                {
                    success = false,
                    message = $"Error al obtener pedidos de cocina: {ex.Message}"
                });
            }
        }


        [HttpGet("crepes/caja-actual")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPedidosCrepesEnCajaActual(
   [FromQuery] int pageNumber = 1,
   [FromQuery] int pageSize = 10,
   [FromQuery] string search = "",
   [FromQuery] string estado = "",
   [FromQuery] string orderBy = ""
)
        {
            try
            {
                // 1. Validación de parámetros básicos
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;

                // 2. Verificar si hay caja abierta (Regla de negocio)
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();
                if (cajaAbierta == null)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "No hay cajas abiertas actualmente"
                    });
                }

                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosCrepesEnCajaActual(
                    pageNumber,
                    pageSize,
                    search,
                    estado,
                    orderBy
                );

                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos de cócteles: {ex.Message}"
                });
            }
        }



        [HttpGet("pizza/caja-actual")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPedidosPizzaEnCajaActual(
         [FromQuery] int pageNumber = 1,
         [FromQuery] int pageSize = 10,
         [FromQuery] string search = "",
         [FromQuery] string estado = "",
         [FromQuery] string orderBy = ""
     )
        {
            try
            {
                // 1. Validación de parámetros básicos
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1) pageSize = 10;

                // 2. Verificar si hay caja abierta (Regla de negocio)
                var cajaAbierta = await _cajaRepository.GetCajaAbierta();
                if (cajaAbierta == null)
                {
                    return BadRequest(new ResponseCommonDTO
                    {
                        success = false,
                        message = "No hay cajas abiertas actualmente"
                    });
                }

                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosPizzaEnCajaActual(
                    pageNumber,
                    pageSize,
                    search,
                    estado,
                    orderBy
                );

                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos de cócteles: {ex.Message}"
                });
            }
        }







        [HttpGet("caja-actual/delivery")]

        public async Task<IActionResult> GetPedidosCajaActualDeliverysEntregado(

           [FromQuery] int pageNumber,
           [FromQuery] int pageSize,
           [FromQuery] string search = "",
           [FromQuery] string estado = "",
           [FromQuery] string orderBy = ""
           )
        {
            try
            {
                var idUsuario = int.Parse(
                User.FindFirst("idUsuario")!.Value
                );
                var rolUsuario = User.FindFirst(ClaimTypes.Role)?.Value;
                // Validar parámetros
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosByCajaActualDeliverys(
                    idUsuario,
                    rolUsuario?.ToUpper(),
                    pageNumber,
                    pageSize,
                    search, estado,
                    orderBy);


                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos: {ex.Message}"
                });
            }
        }

[HttpGet("cocina/cocteles")]
public async Task<IActionResult> GetPedidosCocinaCocteles()
{
    var pedidos = await _pedidoRepository.GetPedidosCocinaCategoria("COCTELES");
    return Ok(pedidos);
}

[HttpGet("cocina/postres")]
public async Task<IActionResult> GetPedidosCocinaPostres()
{
    var pedidos = await _pedidoRepository.GetPedidosCocinaCategoria("POSTRES");
    return Ok(pedidos);
}

[HttpGet("cocina/crepes")]
public async Task<IActionResult> GetPedidosCocinaCrepes()
{
    var pedidos = await _pedidoRepository.GetPedidosCocinaCategoria("CREPES");
    return Ok(pedidos);
}

[HttpGet("cocina/pizza")]
public async Task<IActionResult> GetPedidosCocinaPizza()
{
    var pedidos = await _pedidoRepository.GetPedidosCocinaCategoria("PIZZA Y HELADO");
    return Ok(pedidos);
}
[HttpGet("recuento-enviados")]
public async Task<IActionResult> GetRecuentoPlatosEnviados()
{
    try
    {
        var recuento = await _pedidoRepository.GetRecuentoPlatosEnviados();
        return Ok(recuento);
    }
    catch (Exception ex)
    {
        return StatusCode(500, new { message = "Error al obtener recuento de platos", error = ex.Message });
    }
}
        [HttpGet("caja-actual")]
        [Authorize]

        public async Task<IActionResult> GetPedidosCajaActual(

            [FromQuery] int pageNumber,
            [FromQuery] int pageSize,
            [FromQuery] string search = "",
            [FromQuery] string estado = "",
            [FromQuery] string orderBy = ""
            )
        {
            try
            {
                var idUsuario = int.Parse(
                User.FindFirst("idUsuario")!.Value
                );
                var rolUsuario = User.FindFirst(ClaimTypes.Role)?.Value;
                // Validar parámetros
                if (pageNumber < 1) pageNumber = 1;
                if (pageSize < 1 || pageSize > 100) pageSize = 10;

                var (pedidos, totalCount) = await _pedidoRepository.GetPedidosByCajaActual(
                    idUsuario,
                    rolUsuario?.ToUpper(),
                    pageNumber,
                    pageSize,
                    search, estado,
                    orderBy);


                return Ok(new
                {
                    data = pedidos,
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
                    message = $"Error al obtener pedidos: {ex.Message}"
                });
            }
        }

        
    }
}
