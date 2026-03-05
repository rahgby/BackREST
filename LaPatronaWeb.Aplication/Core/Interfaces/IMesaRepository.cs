using LaPatronaWeb.DTO;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IMesaRepository
    {
        public Task<List<MesaDTO>> getList(string pSearch = "");
        public Task<List<MesaDTO>> AllMesas(string pSearch = "");
        public Task<MesaDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(MesaDTO pItem);
        public Task<ResponseCommonDTO> updateItem(MesaDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        public Task<List<MesaDTO>> GetMesasDisponibles(int? idUsuario = null);
 public Task<List<MesaDTO>> GetMesasParaEdicion(int idUsuario);
        public Task<ResponseCommonDTO> UnirMesas(UnirMesasDTO input);

        public Task<ResponseCommonDTO> DividirMesas(DividirMesasDTO input);

        Task<List<AreaMapaDTO>> GetMapaGlobalCaja();

        Task<(List<MesaDTO> mesas, int TotalCount)> GetMesasList(
        int? idUsuario, 
        int pageNumber = 1, 
        int pageSize = 10, 
        string pSearch = "", 
        string area = ""
    );

    }
}