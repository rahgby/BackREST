using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.Aplication.Infraestructure.Repository;
using LaPatronaWeb.DTO;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface ICategoriaRepository
    {
        public Task<List<CategoriaSuministroDTO>> getList(string pSearch="");
        public Task<ResponseCommonDTO> saveItem(CategoriaSuministroDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);

        public Task<CategoriaSuministroDTO> getById(int pId);
        
    }
}
