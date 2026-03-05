using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Infraestructure.Repository;
using LaPatronaWeb.DTO;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface ICategoriaPlatoRepository
    {
        public Task<List<CategoriaPlatoDTO>> getList(string pSearch="");
        public Task<ResponseCommonDTO> saveItem(CategoriaPlatoDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);

        public Task<CategoriaPlatoDTO> getById(int pId);
        
    }
}
