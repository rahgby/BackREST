using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text;
using System.Threading.Tasks;
using LaPatronaWeb.Aplication.Core.Helpers;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class UsuarioRepository : IUsuarioRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public UsuarioRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // LISTA TODOS
        public Task<List<UsuarioDTO>> getAllList(string pSearch = "")
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty() // Left join para DIA
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,

                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).Where(x => x.Nombre.Contains(pSearch) || x.Apellido.Contains(pSearch) || x.Codigo.Contains(pSearch) || x.Documento.Contains(pSearch) || x.TipoDoc.Contains(pSearch) || x.Rol.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // LISTA ACTIVOS
        public Task<List<UsuarioDTO>> getList(string pSearch = "")
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty() // Left join para DIA
                             where c.Estado && d.Nombre != "Superadmin"
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,

                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).Where(x => x.Nombre.Contains(pSearch) || x.Apellido.Contains(pSearch) || x.Codigo.Contains(pSearch) || x.Documento.Contains(pSearch) || x.TipoDoc.Contains(pSearch) || x.Rol.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // BUSCAR POR ID
        public Task<UsuarioDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty() // Left join para DIA
                             where c.IdUsuario == pId
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).FirstOrDefault();

                if (query == null)
                {
                    return Task.FromResult(new UsuarioDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new UsuarioDTO());
            }
        }

        public async Task<string?> GetRolByUsuarioId(int usuarioId)
        {
            try
            {
                var rol = await (from c in _context.USUARIO
                                 join d in _context.ROL on c.IdRol equals d.IdRol
                                 where c.IdUsuario == usuarioId
                                 select d.Nombre).FirstOrDefaultAsync();

                return rol;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] al obtener rol: {ex.Message}");
                return null;
            }
        }

        // OBTENER USUARIOS POR ROL ACTIVOS
        public Task<List<UsuarioDTO>> getUsuariosPorRolActivos(int idRol)
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty() // Left join para DIA
                             where c.IdRol == idRol && c.Estado // Filtra por IdRol y estado activo
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // ACTUALIZAR
        public Task<ResponseCommonDTO> updateItem(UsuarioDTO pItem)
        {
            try
            {
                var queryChek = (from c in _context.USUARIO where c.IdUsuario == pItem.IDUsuario select c).FirstOrDefault();
                if (queryChek == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El usuario no existe" });
                }

                queryChek.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? queryChek.Nombre : pItem.Nombre;
                queryChek.Estado = pItem.Estado;
                queryChek.Apellido = string.IsNullOrEmpty(pItem.Apellido) ? queryChek.Apellido : pItem.Apellido;
                queryChek.IdRol = pItem.IdRol == 0 ? queryChek.IdRol : pItem.IdRol;
                queryChek.IdDia = pItem.IdDia == 0 ? queryChek.IdDia : pItem.IdDia;
                queryChek.Codigo = string.IsNullOrEmpty(pItem.Codigo) ? queryChek.Codigo : pItem.Codigo;
                queryChek.Password = string.IsNullOrEmpty(pItem.Password) ? queryChek.Password : pItem.Password;
                queryChek.Correo = string.IsNullOrEmpty(pItem.Correo) ? queryChek.Correo : pItem.Correo;
                queryChek.TipoDoc = string.IsNullOrEmpty(pItem.TipoDoc) ? queryChek.TipoDoc : pItem.TipoDoc;
                queryChek.Documento = string.IsNullOrEmpty(pItem.Documento) ? queryChek.Documento : pItem.Documento;
                queryChek.Telefono = string.IsNullOrEmpty(pItem.Telefono) ? queryChek.Telefono : pItem.Telefono;
                queryChek.FechaEliminado = pItem.FechaEliminado ?? queryChek.FechaEliminado;
                queryChek.Sueldo = pItem.Sueldo;

                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Usuario actualizado satisfactoriamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar: " + ex.Message });
            }
        }

        // BORRAR
        public async Task<ResponseCommonDTO> deleteItem(int pId, int idUsuarioInt, string ipOrigen)
        {
        
            if (pId == idUsuarioInt)
            {
                return new ResponseCommonDTO { success = false, message = "No puedes desactivar tu propia cuenta." };
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                using var transaction = await _context.Database.BeginTransactionAsync();
                try
                {
                    // 2. Buscar al usuario a eliminar
                    var usuarioADesactivar = await _context.USUARIO.FindAsync(pId);
                    if (usuarioADesactivar == null)
                    {
                        return new ResponseCommonDTO { success = false, message = "El usuario a desactivar no existe." };
                    }

                    var admin = await _context.USUARIO.FindAsync(idUsuarioInt);
                    string nombreAdmin = admin?.Nombre ?? "Admin Desconocido";

                    usuarioADesactivar.Estado = false;
                    usuarioADesactivar.FechaEliminado = DateTime.Now;
                    usuarioADesactivar.TokenVersion += 1;
                    _context.USUARIO.Update(usuarioADesactivar);
                    

                    var log = new AuditLog
                    {
                        UsuarioId = idUsuarioInt,
                        UsuarioNombre = nombreAdmin,
                        Accion = "ELIMINAR USUARIO",
                        Entidad = "USUARIO",
                        EntidadId = pId,
                        DatosAnteriores = "ACTIVO",
                        DatosNuevos = "ESTADO: DESACTIVADO / SESIÓN INVALIDADA",
                        IpOrigen = ipOrigen,
                        FechaHora = DateTime.Now
                    };

                    _context.AUDITLOG.Add(log);

                    // 7. Guardar y confirmar
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return new ResponseCommonDTO { success = true, message = $"Usuario {usuarioADesactivar.Nombre} desactivado correctamente." };
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return new ResponseCommonDTO { success = false, message = "Error: " + ex.Message };
                }
            });
        }

        // GUARDAR
        public Task<ResponseCommonDTO> saveItem(UsuarioDTO pItem)
        {
            try
            {
                var user = new Usuario
                {
                    IdUsuario = pItem.IDUsuario,
                    Password = pItem.Password,
                    Codigo = pItem.Codigo,
                    Estado = pItem.Estado,
                    Nombre = pItem.Nombre,
                    Correo = pItem.Correo,
                    Apellido = pItem.Apellido,
                    TipoDoc = pItem.TipoDoc,
                    Documento = pItem.Documento,
                    Telefono = pItem.Telefono,
                    IdRol = pItem.IdRol,
                    IdDia = pItem.IdDia,
                    FechaIngreso = pItem.FechaRegistro,
                    Sueldo = pItem.Sueldo,
                    TokenVersion = 1
                };

                _context.USUARIO.Add(user);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Usuario guardado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear: " + ex.Message });
            }
        }

        // LISTA INACTIVOS
        public Task<List<UsuarioDTO>> getInactivosList(string pSearch = "")
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty()
                             where !c.Estado
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).Where(x => x.Nombre.Contains(pSearch) || x.Apellido.Contains(pSearch) || x.Codigo.Contains(pSearch) || x.Documento.Contains(pSearch) || x.TipoDoc.Contains(pSearch) || x.Rol.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }


        // RECUPERAR USUARIO
        public async Task<ResponseCommonDTO> RecuperarUsuario(int pId)
        {
            try
            {
                var usuario = await _context.USUARIO.FirstOrDefaultAsync(u => u.IdUsuario == pId);
                if (usuario == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El usuario no existe." };
                }

                usuario.Estado = true;
                usuario.FechaEliminado = null;

                await _context.SaveChangesAsync();

                return new ResponseCommonDTO { success = true, message = "Usuario recuperado correctamente." };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = "Error al recuperar el usuario: " + ex.Message };
            }
        }

        /*public Task<List<UsuarioDTO>> getUsuariosPorAreaActivos(int idArea)
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty()
                             where c.IdArea == idArea && c.Estado
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Area = e != null ? e.Nombre : null,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        */




        public Task<List<UsuarioDTO>> getUsuariosPorDiaActivos(int idDia)
        {
            var list = new List<UsuarioDTO>();
            try
            {
                var query = (from c in _context.USUARIO
                             join d in _context.ROL on c.IdRol equals d.IdRol
                             join f in _context.DIA on c.IdDia equals f.IdDia into diaJoin
                             from f in diaJoin.DefaultIfEmpty()
                             where c.IdDia == idDia && c.Estado
                             select new UsuarioDTO
                             {
                                 IDUsuario = c.IdUsuario,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 IdRol = c.IdRol,
                                 IdDia = c.IdDia ?? null,
                                 Codigo = c.Codigo,
                                 Password = c.Password,
                                 Correo = c.Correo,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 Rol = d.Nombre,
                                 Dia = f != null ? f.Nombre : null,
                                 Sueldo = c.Sueldo
                             }).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }


        public async Task<UsuarioDTO?> ValidarLogin(string codigo, string password)
        {
            try
            {
                // 1. Buscar usuario con join a ROL y AREA/DIA
                var query = await (from u in _context.USUARIO
                                   join r in _context.ROL on u.IdRol equals r.IdRol
                                   join d in _context.DIA on u.IdDia equals d.IdDia into diaJoin
                                   from d in diaJoin.DefaultIfEmpty()
                                   where u.Codigo == codigo && u.Estado
                                   select new
                                   {
                                       Usuario = u,
                                       RolNombre = r.Nombre,
                                       DiaNombre = d != null ? d.Nombre : null
                                   }).FirstOrDefaultAsync();

                if (query == null)
                {
                    Console.WriteLine("Usuario no encontrado o inactivo");
                    return null;
                }

                // 2. Debug: Mostrar valores para diagnóstico
                Console.WriteLine($"Password en DB: {query.Usuario.Password}");
                Console.WriteLine($"Password ingresado (encriptado): {PasswordHelper.EncryptPassword(password)}");

                // 3. Validar contraseña (comparar valores encriptados)
                if (query.Usuario.Password != PasswordHelper.EncryptPassword(password))
                {
                    Console.WriteLine("Las contraseñas no coinciden");
                    return null;
                }

                // 4. Validar que el rol sea permitido (Administrador, Supervisor, Caja, Cocina o Mesero)
                // Lista de roles permitidos - Ajusta los IDs según tu base de datos
                List<int> rolesPermitidos = new List<int> {
            1, // Administrador
            2, // Mesero
            3, // Supervisor
            4, // Caja
            5,
            6,
            7 ,
            8,
            9
        };

                if (!rolesPermitidos.Contains(query.Usuario.IdRol))
                {
                    Console.WriteLine($"El usuario con rol {query.RolNombre} (ID: {query.Usuario.IdRol}) no tiene permisos para acceder");
                    return null;
                }

                // 5. Retornar DTO con todos los campos
                return new UsuarioDTO
                {
                    IDUsuario = query.Usuario.IdUsuario,
                    Estado = query.Usuario.Estado,
                    Nombre = query.Usuario.Nombre,
                    Apellido = query.Usuario.Apellido,
                    Codigo = query.Usuario.Codigo,
                    TipoDoc = query.Usuario.TipoDoc,
                    Documento = query.Usuario.Documento,
                    Correo = query.Usuario.Correo,
                    Telefono = query.Usuario.Telefono,
                    IdRol = query.Usuario.IdRol,
                    IdDia = query.Usuario.IdDia,
                    FechaRegistro = query.Usuario.FechaIngreso,
                    FechaEliminado = query.Usuario.FechaEliminado,
                    Rol = query.RolNombre,
                    Dia = query.DiaNombre,
                    Sueldo = query.Usuario.Sueldo,
                    TokenVersion = query.Usuario.TokenVersion
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en ValidarLogin: {ex.Message}");
                return null;
            }
        }
    }

}
