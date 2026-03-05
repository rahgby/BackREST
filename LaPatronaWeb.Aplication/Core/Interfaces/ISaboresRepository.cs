using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface ISaboresRepository
    {
        public Task<List<SaboresDTO>> getList(string pSearch="");
        public Task<SaboresDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(SaboresDTO pItem);
        public Task<ResponseCommonDTO> updateItem(SaboresDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        public Task<ResponseCommonDTO> reactivateItem(int pId);
        
    }
}