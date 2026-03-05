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
    public interface IAreaRepository
    {
        public Task<List<AreaDTO>> getList(string pSearch = "");

        public Task<AreaDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(AreaDTO pItem);
        public Task<ResponseCommonDTO> updateItem(AreaDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);

        public Task<AreaDTO> getAreaConUsuarios(int pId);
        public Task<List<AreaDTO>> getListMisAreas(int pId);

        public Task<List<AreaDTO>> getListSinUsuarios(string pSearch = "");

        Task<List<int>> AsignarAreasAsync(AsignarAreaDTO dto);

        Task<bool> EliminarAreaAsync(int idUsuario, int idArea);

        

        
        
    }
}