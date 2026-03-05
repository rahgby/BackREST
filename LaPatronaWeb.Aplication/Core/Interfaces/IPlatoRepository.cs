using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IPlatoRepository
    {
        public Task<List<PlatoDTO>> getList(string pSearch = "");
        public Task<List<PlatoDTO>> getAllList(string pSearch = "");
        public Task<PlatoDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(PlatoDTO pItem);
        public Task<ResponseCommonDTO> updateItem(PlatoDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        public Task<ResponseCommonDTO> addAdicionales(int idPlato, List<int> idAdicionales);
        public Task<ResponseCommonDTO> verificarStock(int idPlato, int cantidadRequerida);
Task<(List<PlatoDTO> platos, int TotalCount)> GetPlatosList(
    int pageNumber, 
    int pageSize, 
    string pSearch, 
    int idCategoria
);

    }
}
