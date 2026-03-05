using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using LaPatrona.API.Servces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.Aplication.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace LaPatrona.API.Controllers
{
    [ApiController]
    [Route("sse")] //ruta
    public class SseController : ControllerBase
    {
        private readonly SseService _sseService;

        private readonly IUsuarioRepository _usuarioRepository;

        private readonly IConfiguration _configuration;

        public SseController(SseService sseService, IConfiguration configuration, IUsuarioRepository usuarioRepository)
        {
            _sseService = sseService;
            _usuarioRepository = usuarioRepository;
            _configuration = configuration;
        }

        [HttpGet("conexion")]
        public async Task SsePedidos()
        {
            var accessToken = Request.Query["access_token"];
            Console.WriteLine("🔔 [SSE] Nueva solicitud de conexión recibida (Fix de Roles)");

            if (string.IsNullOrEmpty(accessToken))
            {
                Response.StatusCode = 401;
                return;
            }

            var tokenHandler = new JwtSecurityTokenHandler();

            try
            {
                var validationParams = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = "LaPatrona.API",
                    ValidateAudience = true,
                    ValidAudience = "LaPatronaUI",
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]))
                };

         
                var principal = tokenHandler.ValidateToken(accessToken, validationParams, out _);

                var idUsuario = principal.FindFirst("idUsuario")?.Value;


                var rolRaw = principal.FindFirst("role")?.Value ?? principal.FindFirst(ClaimTypes.Role)?.Value;

                if (string.IsNullOrEmpty(idUsuario) || string.IsNullOrEmpty(rolRaw))
                {
                    Console.WriteLine("❌ [SSE] Token válido pero faltan Claims críticos (idUsuario o Role)");
                    Response.StatusCode = 401;
                    return;
                }

                string rolNormalizado = rolRaw.ToUpper() switch
                {
                    "ADMINISTRADOR" => "Administrador",
                    "MESERO" => "Mesero",
                    "COCINA" => "Cocina",
                    "CAJA" => "Caja",
                    "COCTELES" => "Cocteles",
                    "POSTRES" => "Postres",
                    "CREPES" => "Crepes",
                    "PIZZA Y HELADO" => "Pizza y Helado",
                    _ => rolRaw 
                };

                Console.WriteLine($"✅ [SSE] Conectado: {idUsuario} | Original: {rolRaw} | Registrado como: {rolNormalizado}");

             
                Response.Headers.Add("Content-Type", "text/event-stream");
                Response.Headers.Add("Cache-Control", "no-cache");
                Response.Headers.Add("Connection", "keep-alive");
                Response.Headers.Add("X-Accel-Buffering", "no");

              
                _sseService.RegisterConnection(idUsuario, rolNormalizado, Response);

  
                try
                {
                    
                    await Task.Delay(Timeout.Infinite, HttpContext.RequestAborted);
                }
                catch (OperationCanceledException)
                {
                    Console.WriteLine($"❌ [SSE] Cliente desconectado (Tab cerrada) - Usuario: {idUsuario}");
                }
                finally
                {
                    _sseService.RemoveConnection(idUsuario);
                    Console.WriteLine($"🔌 [SSE] Memoria liberada para usuario {idUsuario}");
                }
            }
            catch (Exception ex)
            {
                Response.StatusCode = 401;
                Console.WriteLine($"❌ [SSE] Error de autenticación o validación: {ex.Message}");
            }
        }
    }
}
