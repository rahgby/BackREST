using LaPatronaWeb.Aplication.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using LaPatronaWeb.Aplication.Core.Entities;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class ClienteRepository : IClienteRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public ClienteRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // Obtener todos los clientes (activos e inactivos)
        public Task<List<ClienteDTO>> getAllList(string pSearch = "")
        {
            var list = new List<ClienteDTO>();
            try
            {
                var query = (from c in _context.CLIENTE
                             select new ClienteDTO
                             {
                                 IDCliente = c.IdCliente,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 Correo = c.Correo,
                                 Password = c.Password,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono ?? null,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 FechaNacimiento = c.FechaNacimiento,
                                 Direccion = c.Direccion // Agrega este campo
                             }).Where(x => x.Nombre.Contains(pSearch) || 
            x.Apellido.Contains(pSearch) || 
            (x.Telefono ?? "").Contains(pSearch) || // MANEJA NULL
            x.Documento.Contains(pSearch) || 
            x.TipoDoc.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // Obtener clientes activos
        public Task<List<ClienteDTO>> getList(string pSearch = "")
        {
            var list = new List<ClienteDTO>();
            try
            {
                var query = (from c in _context.CLIENTE
                             where c.Estado
                             select new ClienteDTO
                             {
                                 IDCliente = c.IdCliente,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 Correo = c.Correo,
                                 Password = c.Password,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono ?? null,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 FechaNacimiento = c.FechaNacimiento,
                                 Direccion = c.Direccion // Agrega este campo
                             }).Where(x => x.Nombre.Contains(pSearch) || 
            x.Apellido.Contains(pSearch) || 
            (x.Telefono ?? "").Contains(pSearch) || // MANEJA NULL
            x.Documento.Contains(pSearch) || 
            x.TipoDoc.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // Obtener cliente por ID
        public Task<ClienteDTO> getById(int pId)
        {
            try
            {
                var query = (from c in _context.CLIENTE
                             where c.IdCliente == pId
                             select new ClienteDTO
                             {
                                 IDCliente = c.IdCliente,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 Correo = c.Correo,
                                 Password = c.Password,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono ?? null,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 FechaNacimiento = c.FechaNacimiento,
                                 Direccion = c.Direccion // Agrega este campo
                             }).FirstOrDefault();

                if (query == null)
                {
                    return Task.FromResult(new ClienteDTO());
                }
                else
                {
                    return Task.FromResult(query);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ClienteDTO());
            }
        }

        // Actualizar un cliente
        public Task<ResponseCommonDTO> updateItem(ClienteDTO pItem)
        {
            try
            {
                var queryChek = (from c in _context.CLIENTE where c.IdCliente == pItem.IDCliente select c).FirstOrDefault();
                if (queryChek == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El Cliente no existe" });
                }

                queryChek.Nombre = string.IsNullOrEmpty(pItem.Nombre) ? queryChek.Nombre : pItem.Nombre;
                queryChek.Estado = pItem.Estado;
                queryChek.Apellido = string.IsNullOrEmpty(pItem.Apellido) ? queryChek.Apellido : pItem.Apellido;
                queryChek.Password = string.IsNullOrEmpty(pItem.Password) ? queryChek.Password : pItem.Password;
                queryChek.Correo = string.IsNullOrEmpty(pItem.Correo) ? queryChek.Correo : pItem.Correo;
                queryChek.TipoDoc = string.IsNullOrEmpty(pItem.TipoDoc) ? queryChek.TipoDoc : pItem.TipoDoc;
                queryChek.Documento = string.IsNullOrEmpty(pItem.Documento) ? queryChek.Documento : pItem.Documento;
                queryChek.Telefono = pItem.Telefono ?? queryChek.Telefono;
                queryChek.FechaEliminado = pItem.FechaEliminado ?? queryChek.FechaEliminado;
                queryChek.Direccion = pItem.Direccion; // Agrega este campo

                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Cliente actualizado satisfactoriamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al actualizar: " + ex.Message });
            }
        }

        // Eliminar un cliente
        public Task<ResponseCommonDTO> deleteItem(int pId)
        {
            try
            {
                var queryChk = (from c in _context.CLIENTE where c.IdCliente == pId select c).FirstOrDefault();
                if (queryChk == null)
                {
                    return Task.FromResult(new ResponseCommonDTO { success = false, message = "El Cliente no existe" });
                }

                queryChk.Estado = false; // Desactivar Cliente
                queryChk.FechaEliminado = DateTime.Now; // Registrar fecha de eliminación

                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Cliente desactivado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al desactivar: " + ex.Message });
            }
        }

        // Guardar un nuevo cliente
        public Task<ResponseCommonDTO> saveItem(ClienteDTO pItem)
        {
            try
            {
                var user = new Cliente
                {
                    IdCliente = pItem.IDCliente,
                    Password = pItem.Password,
                    Estado = pItem.Estado,
                    Nombre = pItem.Nombre,
                    Correo = pItem.Correo,
                    Apellido = pItem.Apellido,
                    TipoDoc = pItem.TipoDoc,
                    Documento = pItem.Documento,
                    Telefono = pItem.Telefono,
                    FechaIngreso = pItem.FechaRegistro,
                    Direccion = pItem.Direccion // Agrega este campo
                };

                _context.CLIENTE.Add(user);
                _context.SaveChanges();

                return Task.FromResult(new ResponseCommonDTO { success = true, message = "Cliente guardado correctamente" });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(new ResponseCommonDTO { success = false, message = "Error al crear: " + ex.Message });
            }
        }

        // Obtener clientes inactivos
        public Task<List<ClienteDTO>> getInactivosList(string pSearch = "")
        {
            var list = new List<ClienteDTO>();
            try
            {
                var query = (from c in _context.CLIENTE
                             where !c.Estado
                             select new ClienteDTO
                             {
                                 IDCliente = c.IdCliente,
                                 Estado = c.Estado,
                                 Nombre = c.Nombre,
                                 Apellido = c.Apellido,
                                 Correo = c.Correo,
                                 Password = c.Password,
                                 TipoDoc = c.TipoDoc,
                                 Documento = c.Documento,
                                 Telefono = c.Telefono ?? null,
                                 FechaEliminado = c.FechaEliminado ?? null,
                                 FechaRegistro = c.FechaIngreso,
                                 FechaNacimiento = c.FechaNacimiento,
                                 Direccion = c.Direccion // Agrega este campo
                             }).Where(x => x.Nombre.Contains(pSearch) || 
            x.Apellido.Contains(pSearch) || 
            (x.Telefono ?? "").Contains(pSearch) || // MANEJA NULL
            x.Documento.Contains(pSearch) || 
            x.TipoDoc.Contains(pSearch)).ToList();

                return Task.FromResult(query);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return Task.FromResult(list);
            }
        }

        // Recuperar un cliente inactivo
        public async Task<ResponseCommonDTO> RecuperarCliente(int pId)
        {
            try
            {
                var cliente = await _context.CLIENTE.FirstOrDefaultAsync(u => u.IdCliente == pId);
                if (cliente == null)
                {
                    return new ResponseCommonDTO { success = false, message = "El Cliente no existe." };
                }

                cliente.Estado = true; // Cambiar el estado a activo
                cliente.FechaEliminado = null; // Limpiar la fecha de eliminado

                await _context.SaveChangesAsync();

                return new ResponseCommonDTO { success = true, message = "Cliente recuperado correctamente." };
            }
            catch (Exception ex)
            {
                return new ResponseCommonDTO { success = false, message = "Error al recuperar el Cliente: " + ex.Message };
            }
        }
    }
}