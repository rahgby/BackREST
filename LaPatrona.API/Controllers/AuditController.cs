using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Infraestructure.Data; // Ajusta según tu namespace real

namespace LaPatrona.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
     [Authorize(Roles = $"{Roles.SuperAdmin}")]
    public class AuditController : ControllerBase
    {
        private readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public AuditController(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> GetAuditLogs(
            [FromQuery] string? entidad, 
            [FromQuery] int page = 1, 
            [FromQuery] int pageSize = 10)
        {
            try
            {
                // 1. Iniciamos la consulta (IQueryable para no traer todo a memoria aún)
                var query = _context.AUDITLOG.AsNoTracking();

                // 2. Filtro por Entidad (Opcional)
                if (!string.IsNullOrEmpty(entidad))
                {
                    query = query.Where(x => x.Entidad == entidad);
                }

                // 3. Contar total para la paginación
                var totalRecords = await query.CountAsync();

                // 4. Paginación y Orden descendente
                var logs = await query
                    .OrderByDescending(x => x.FechaHora)
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                return Ok(new
                {
                    success = true,
                    total = totalRecords,
                    page = page,
                    pageSize = pageSize,
                    data = logs
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }
    }

}