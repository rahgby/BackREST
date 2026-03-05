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
     public interface IPropinasRepository
    {
        Task<List<PropinasDTO>> getAllList(string pSearch = "");
        Task<PropinasDTO> getById(int pId);
        Task<ResponseCommonDTO> saveItem(PropinasDTO pItem);
        Task<ResponseCommonDTO> updateItem(PropinasDTO pItem);
        Task<ResponseCommonDTO> deleteItem(int pId);
        Task<decimal> GetTotalPropinasPorUsuarioHoy(int usuarioId);
        Task<decimal> GetTotalPropinasPorUsuario(int usuarioId); 
        Task<PropinasDTO> GetPropinaPorPedido(int idPedido);
        Task<ResponseCommonDTO> deleteAll();
        Task<decimal> GetTotalPropinasDuranteCajaActual();
        Task<List<PropinasDTO>> GetPropinasDuranteCajaActual();

    }
}