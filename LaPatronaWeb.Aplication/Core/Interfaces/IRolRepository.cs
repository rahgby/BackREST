using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IRolRepository
    {
        public Task<List<RolDTO>> getList(string pSearch="");

        public Task<RolDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(RolDTO pItem);
        public Task<ResponseCommonDTO> updateItem(RolDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        
    }
}
