using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IAdicionalRepository
    {
        Task<List<AdicionalDTO>> getAllList(string pSearch = "");
        Task<List<AdicionalDTO>> getList(string pSearch = "");
        Task<AdicionalDTO> getById(int pId);
        Task<ResponseCommonDTO> updateItem(AdicionalDTO pItem);
        Task<ResponseCommonDTO> deleteItem(int pId);
        Task<ResponseCommonDTO> saveItem(AdicionalDTO pItem);
   

 
    }
}
