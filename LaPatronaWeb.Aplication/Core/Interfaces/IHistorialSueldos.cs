using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using LaPatronaWeb.Aplication.Core.Interfaces; // Para las interfaces
using LaPatronaWeb.Aplication.Infraestructure.Repository; // Para las implementaciones
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
     public interface IHistorialSueldosRepository
    {
        Task<List<HistorialSueldosDTO>> getList(string pSearch = "");
        Task<HistorialSueldosDTO> getById(int pId);
        Task<ResponseCommonDTO> saveItem(HistorialSueldosDTO pItem);
        Task<ResponseCommonDTO> updateItem(HistorialSueldosDTO pItem);
        Task<ResponseCommonDTO> deleteItem(int pId);
        Task<HistorialSueldosDTO> GetByUsuarioId(int usuarioId);
        
        
    }
}