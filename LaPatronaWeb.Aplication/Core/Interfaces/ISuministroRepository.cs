using LaPatronaWeb.DTO;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface ISuministroRepository
    {
        public Task<List<SuministroDTO>> getList(string pSearch = "");
        public Task<List<SuministroDTO>> AllSuministros(string pSearch = "");
        public Task<SuministroDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(SuministroDTO pItem);
        public Task<ResponseCommonDTO> updateItem(SuministroDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        
    }
}
