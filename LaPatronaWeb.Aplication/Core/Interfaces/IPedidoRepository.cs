using LaPatronaWeb.DTO;


namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IPedidoRepository
    {
        public Task<List<PedidoDTO>> GetList(string pSearch = "");
        public Task<PedidoDTO> GetPedidoById(int idPedido);
        public Task<ResponseCommonDTO> SavePedido(PedidoDTO pItems, int idUsuarioInt, string ipOrigen);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        public Task<ResponseCommonDTO> AddDetallePedido(DetallePedidoDTO detalle);
        public Task<ResponseCommonDTO> RemoveDetallePedido(int idDetalle);
        public Task<ResponseCommonDTO> UpdateDetallePedido(DetallePedidoDTO detalle);
        public Task<ResponseCommonDTO> AddDetallePedidoAdicional(DetallePedidoAdicionalDTO detalleAdicional);
        public Task<ResponseCommonDTO> RemoveDetallePedidoAdicional(int idDetalleAdicional);
        public Task<ResponseCommonDTO> UpdateDetallePedidoAdicional(DetallePedidoAdicionalDTO detalleAdicional);
        public Task<ResponseCommonDTO> ActualizarUltimaModificacion(int idPedido, DateTime ultimaModificacion);
        public Task<List<DetalleAdicionalPlatoDTO>> GetAdicionalesByPlato(int idPlato);
        public Task<ResponseCommonDTO> PatchEstadoPedido(int idPedido, string nuevoEstado, int idUsuarioInt, string ipOrigen);
        public Task<List<SaboresDTO>> GetSaboresByPlato(int idPlato);
        public Task<List<string>> GetTiposPapasDisponibles();

        public Task<ResponseCommonDTO> PatchCancelarPedido(int idPedido, string nuevoEstado, int idUsuarioAccion, string ipOrigen);
        public Task<List<PedidoDTO>> GetPedidosByUsuario(int idUsuario);
        public Task<ResponseCommonDTO> UpdatePedidoCompleto(PedidoDTO pedidoDto);

        public Task<ResponseCommonDTO> CrearDelivery(DeliveryPagadoRequestDTO input);
public Task<List<RecuentoPlatosEnviadosDTO>> GetRecuentoPlatosEnviados();
        public Task<ResumenCuentaDTO> GetResumenPorMesa(int idMesa);
        public Task<List<PedidoDTO>> GetPedidosCocinaCategoria(string categoria);
        Task<(List<MesaCardDTO> Mesas, int TotalCount)> GetMisMesasResumen(
   int idUsuario,
   int pageNumber,
   int pageSize,
   string pSearch
);

        public Task<List<PedidoDTO>> GetListCocina(string pSearch = "");
        public Task<(List<PedidoDTO> Pedidos, int TotalCount)> GetPedidosByCajaActual(
                int? idUsuario,
                string rolUsuario,
                int pageNumber = 1,
                int pageSize = 10,
                string pSearch = "", string estado = "", string orderBy = "");

        public Task<(List<PedidoDTO> Pedidos, int TotalCount)> GetPedidosByCajaActualDeliverys(
        int? idUsuario,
        string rolUsuario,
        int pageNumber = 1,
        int pageSize = 10,
        string pSearch = "", string estado = "", string orderBy = "");
        Task<(List<PedidoDTO> data, int totalCount)> GetPedidosPostresEnCajaActual(
            int pageNumber,
            int pageSize,
            string search,
            string estado,
            string orderBy
        );

        Task<(List<PedidoDTO> data, int totalCount)> GetPedidosCrepesEnCajaActual(
            int pageNumber,
            int pageSize,
            string search,
            string estado,
            string orderBy
        );
        Task<(List<PedidoDTO> data, int totalCount)> GetPedidosPizzaEnCajaActual(
            int pageNumber,
            int pageSize,
            string search,
            string estado,
            string orderBy
        );
        public Task<int> ObtenerUltimoPedidoIdAsync();
        public Task<(List<PedidoDTO> pedidos, int totalCount)> GetPedidosCoctelesEnCajaActual(
            int pageNumber,
            int pageSize,
            string search,
            string estado,
            string orderBy
        );
        public Task<bool> PedidoContieneCategoriaAsync(PedidoDTO pedido, string categoria);
    }
}
