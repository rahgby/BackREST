using LaPatronaWeb.Aplication.Core.Interfaces;
using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Infraestructure.Data;
using LaPatronaWeb.DTO;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Infraestructure.Repository
{
    public class SaboresRepository : ISaboresRepository
    {
        protected readonly ConfigContext _context;
        private readonly IConfiguration _configuration;

        public SaboresRepository(ConfigContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<ResponseCommonDTO> deleteItem(int pId)
{
    try
    {
        var sabor = await _context.SABORES.FindAsync(pId);
        if (sabor == null)
        {
            return new ResponseCommonDTO { success = false, message = "El sabor no existe" };
        }

        sabor.Estado = false; // Borrado lógico
        await _context.SaveChangesAsync();

        return new ResponseCommonDTO { success = true, message = "Sabor desactivado correctamente" };
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.ToString());
        return new ResponseCommonDTO { success = false, message = "Error al eliminar: " + ex.Message };
    }
}

       public async Task<ResponseCommonDTO> saveItem(SaboresDTO pItem)
    {
        try
        {
            // Validar existencia previa
            if (_context.SABORES.Any(s => s.Nombre == pItem.Nombre && s.IdPlato == pItem.IDPlato))
            {
                return new ResponseCommonDTO { success = false, message = "Ya existe un sabor con este nombre en el plato" };
            }

            var sabores = new Sabores
            {
                IdSabor = pItem.IDSabor,
                Nombre = pItem.Nombre,
                IdPlato = pItem.IDPlato,
                Estado = pItem.Estado
            };

            _context.SABORES.Add(sabores);
            await _context.SaveChangesAsync();

            return new ResponseCommonDTO { success = true, message = "Sabor guardado correctamente" };
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            return new ResponseCommonDTO { success = false, message = "Error al guardar: " + ex.Message };
        }
    }

    public async Task<SaboresDTO> getById(int pId)
    {
        try
        {
            return await (from s in _context.SABORES
                         join c in _context.PLATO on s.IdPlato equals c.IdPlato
                         where s.IdSabor == pId
                         select new SaboresDTO
                         {
                             IDSabor = s.IdSabor,
                             Nombre = s.Nombre,
                             IDPlato = s.IdPlato,
                             Plato = c.Nombre,
                             Estado = s.Estado
                         }).FirstOrDefaultAsync() ?? new SaboresDTO();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            return new SaboresDTO();
        }
    }
public async Task<ResponseCommonDTO> reactivateItem(int pId)
{
    try
    {
        var sabor = await _context.SABORES.FindAsync(pId);
        if (sabor == null)
        {
            return new ResponseCommonDTO { 
                success = false, 
                message = "El sabor no existe" 
            };
        }

        if (sabor.Estado)
        {
            return new ResponseCommonDTO { 
                success = false, 
                message = "El sabor ya está activo" 
            };
        }

        sabor.Estado = true;
        await _context.SaveChangesAsync();

        return new ResponseCommonDTO { 
            success = true, 
            message = "Sabor reactivado correctamente" 
        };
    }
    catch (Exception ex)
    {
        Console.WriteLine(ex.ToString());
        return new ResponseCommonDTO { 
            success = false, 
            message = "Error al reactivar: " + ex.Message 
        };
    }
}
    public async Task<List<SaboresDTO>> getList(string pSearch = "")
    {
        try
        {
            return await (from s in _context.SABORES
                         join c in _context.PLATO on s.IdPlato equals c.IdPlato
                         where string.IsNullOrEmpty(pSearch) || s.Nombre.Contains(pSearch)
                         
                         select new SaboresDTO
                         {
                             IDSabor = s.IdSabor,
                             Nombre = s.Nombre,
                             IDPlato = s.IdPlato,
                             Plato = c.Nombre,
                             Estado = s.Estado
                         }).ToListAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine(ex.ToString());
            return new List<SaboresDTO>();
        }
    }

   public async Task<ResponseCommonDTO> updateItem(SaboresDTO pItem)
{
    try
    {
        Console.WriteLine($"=== ACTUALIZANDO SABOR ===");
        Console.WriteLine($"IDSabor: {pItem.IDSabor}");
        Console.WriteLine($"Nombre: {pItem.Nombre}");
        Console.WriteLine($"IDPlato: {pItem.IDPlato}");
        Console.WriteLine($"Estado: {pItem.Estado}");
        
        // 1. Buscar el sabor actual
        var saborActual = await _context.SABORES.FindAsync(pItem.IDSabor);
        if (saborActual == null)
        {
            Console.WriteLine($"❌ Sabor con ID {pItem.IDSabor} no encontrado");
            return new ResponseCommonDTO { 
                success = false, 
                message = "Sabor no encontrado" 
            };
        }
        
        Console.WriteLine($"Sabor actual encontrado: ID={saborActual.IdSabor}, Nombre={saborActual.Nombre}, IDPlato={saborActual.IdPlato}");
        
        // 2. Verificar si el nombre o el plato han cambiado
        bool nombreCambio = saborActual.Nombre != pItem.Nombre;
        bool platoCambio = saborActual.IdPlato != pItem.IDPlato;
        
        if (nombreCambio || platoCambio)
        {
            Console.WriteLine($"Cambios detectados: Nombre={nombreCambio}, Plato={platoCambio}");
            
            // 3. Verificar si ya existe otro sabor con el mismo nombre en el mismo plato
            // IMPORTANTE: Excluir el sabor actual de la búsqueda
            var existeDuplicado = await _context.SABORES
                .AnyAsync(s => s.IdSabor != pItem.IDSabor && 
                               s.Nombre == pItem.Nombre && 
                               s.IdPlato == pItem.IDPlato);
            
            if (existeDuplicado)
            {
                Console.WriteLine($"❌ Ya existe un sabor con nombre '{pItem.Nombre}' en el plato ID {pItem.IDPlato}");
                return new ResponseCommonDTO { 
                    success = false, 
                    message = $"Ya existe un sabor con el nombre '{pItem.Nombre}' en este plato" 
                };
            }
        }
        else
        {
            Console.WriteLine($"No hay cambios en nombre o plato");
        }
        
        // 4. Verificar que el plato exista
        var platoExiste = await _context.PLATO.AnyAsync(p => p.IdPlato == pItem.IDPlato);
        if (!platoExiste)
        {
            Console.WriteLine($"❌ Plato con ID {pItem.IDPlato} no existe");
            return new ResponseCommonDTO { 
                success = false, 
                message = $"El plato con ID {pItem.IDPlato} no existe" 
            };
        }
        
        // 5. Actualizar propiedades
        saborActual.Nombre = pItem.Nombre;
        saborActual.IdPlato = pItem.IDPlato;
        saborActual.Estado = pItem.Estado;
        
        Console.WriteLine($"Guardando cambios...");
        
        // 6. Guardar cambios
        await _context.SaveChangesAsync();
        
        Console.WriteLine($"✅ Sabor actualizado exitosamente");
        return new ResponseCommonDTO { 
            success = true, 
            message = "Sabor actualizado correctamente" 
        };
    }
    catch (DbUpdateException dbEx)
    {
        Console.WriteLine($"❌ DbUpdateException: {dbEx.Message}");
        if (dbEx.InnerException != null)
        {
            Console.WriteLine($"❌ Inner Exception: {dbEx.InnerException.Message}");
            
            // Verificar si es error de restricción única
            if (dbEx.InnerException.Message.Contains("UNIQUE KEY constraint 'UQ_Sabor_Plato'"))
            {
                return new ResponseCommonDTO { 
                    success = false, 
                    message = "Ya existe un sabor con este nombre en el plato seleccionado. Por favor, elija un nombre diferente." 
                };
            }
        }
        
        return new ResponseCommonDTO { 
            success = false, 
            message = $"Error de base de datos: {dbEx.InnerException?.Message ?? dbEx.Message}" 
        };
    }
    catch (Exception ex)
    {
        Console.WriteLine($"❌ Exception en updateItem: {ex.ToString()}");
        return new ResponseCommonDTO { 
            success = false, 
            message = $"Error al actualizar: {ex.Message}" 
        };
    }
}
    }
}