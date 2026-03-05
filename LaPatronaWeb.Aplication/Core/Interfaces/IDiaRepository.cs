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
     public interface IDiaRepository
    {
        Task<List<DiaDTO>> getList(string pSearch = "");
        Task<DiaDTO> getById(int pId);
        Task<ResponseCommonDTO> saveItem(DiaDTO pItem);
        Task<ResponseCommonDTO> updateItem(DiaDTO pItem);
        Task<ResponseCommonDTO> deleteItem(int pId);
    }
}