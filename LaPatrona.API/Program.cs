using System.Text;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.Aplication.Infraestructure.Repository;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using LaPatrona.API.Controllers.Hubs;
using Microsoft.OpenApi.Models;
using LaPatrona.API.Servces;

namespace LaPatrona.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container
            builder.Services.AddControllers();

            // Swagger/OpenAPI configuration
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "LaPatrona API", Version = "v1" });

                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Ejemplo: 'Bearer {token}'",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        new string[] {}
                    }
                });
            });

            // JWT Authentication
            builder.Services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = builder.Configuration["Jwt:Issuer"],
                    ValidAudience = builder.Configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
                };

                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        // 1. Extraer ID y Versión del Token que llega
                        var userId = context.Principal?.FindFirst("idUsuario")?.Value;
                        var tokenVersionClaim = context.Principal?.FindFirst("TokenVersion")?.Value;

                        // Si el token no tiene esos datos, es inválido (o muy viejo)
                        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(tokenVersionClaim))
                        {
                            context.Fail("Token incompleto o corrupto");
                            return;
                        }

                        // 2. Obtener acceso a la Base de Datos (Scope actual)
                        var dbContext = context.HttpContext.RequestServices.GetRequiredService<ConfigContext>();

                        // 3. Buscar al usuario REAL en la BD
                        // Usamos FindAsync que es rapidísimo porque busca por PK en memoria/índice
                        var user = await dbContext.USUARIO.FindAsync(int.Parse(userId));

                        // 4. EL JUICIO FINAL: Comparar Token vs Base de Datos
                        if (user == null)
                        {
                            context.Fail("Usuario no encontrado"); // Fue borrado físicamente
                        }
                        else if (!user.Estado)
                        {
                            context.Fail("Usuario desactivado"); // Fue baneado (Estado = false)
                        }
                        else if (user.TokenVersion.ToString() != tokenVersionClaim)
                        {
                            // AQUÍ OCURRE LA MAGIA:
                            // El token dice "1", la BD dice "2". ¡Pa' fuera!
                            context.Fail("Sesión invalidada / Token revocado");
                        }
                    }
                };
            });

            // SignalR
            builder.Services.AddSignalR();

            // Database Context
            builder.Services.AddDbContext<ConfigContext>(options =>
            {
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("LaPatronaDB"),
                    sqlOptions =>
                    {
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 5,
                            maxRetryDelay: TimeSpan.FromSeconds(30),
                            errorNumbersToAdd: null);
                    });
                options.EnableDetailedErrors();
                options.EnableSensitiveDataLogging(); // Solo en desarrollo
            });

            // Repository Dependency Injection
            builder.Services.AddScoped<IRolRepository, RolRepository>();
            builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
            builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
            builder.Services.AddScoped<ICategoriaPlatoRepository, CategoriaPlatoRepository>();
            builder.Services.AddScoped<IAdicionalRepository, AdicionalRepository>();
            builder.Services.AddScoped<ISuministroRepository, SuministroRepository>();
            builder.Services.AddScoped<IPlatoRepository, PlatoRepository>();
            builder.Services.AddScoped<IAreaRepository, AreaRepository>();
            builder.Services.AddScoped<IDiaRepository, DiaRepository>();
            builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
            builder.Services.AddScoped<IPropinasRepository, PropinasRepository>();
            builder.Services.AddScoped<IHistorialSueldosRepository, HistorialSueldosRepository>();
            builder.Services.AddScoped<IPedidoRepository, PedidoRepository>();
            builder.Services.AddScoped<ISaboresRepository, SaboresRepository>();
            builder.Services.AddScoped<ICajaRepository, CajaRepository>();
            builder.Services.AddScoped<IVentaRepository, VentaRepository>();
            builder.Services.AddScoped<IMesaRepository, MesaRepository>();
            builder.Services.AddSingleton<SseService>();

            // CORS Policy - DEFINIDA CORRECTAMENTE
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowFrontend", policy =>
                {
                    policy.WithOrigins(
                        "http://localhost:4200",
                        "http://192.168.137.176:4200",  // IP de tu PC
                        "http://172.20.10.3:4200",
                        "https://patrona.mycustomdevs.com"

                    )
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
                });

                // Política más permisiva para desarrollo
                options.AddPolicy("AllowAll", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });

            builder.Services.AddAuthorization();

            // Build app
            var app = builder.Build();

            // Map hubs
            app.MapHub<PedidosHub>("/hub/pedidos");

            // Swagger UI
            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // IMPORTANTE: Usar la política correcta
            app.UseCors("AllowFrontend"); // O "AllowAll" para pruebas

            // Authentication & Authorization
            app.UseAuthentication();
            app.UseAuthorization();

            // Map Controllers
            app.MapControllers();

            // Run app
            app.Run();
        }
    }
}