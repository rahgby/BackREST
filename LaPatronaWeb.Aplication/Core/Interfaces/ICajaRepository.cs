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
    public interface ICajaRepository
    {
        public Task<List<CajaDTO>> getList(string pSearch="");
        public Task<CajaDTO> GetCajaAbierta();
        public Task<CajaDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(CajaDTO pItem);
        public Task<ResponseCommonDTO> updateItem(CajaDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        public Task<ResponseCommonDTO> PatchCaja(int id, CajaDTO patchDTO);
        public Task<List<PedidoDTO>> GetPedidosEntregadosDuranteCajaAbierta();
        public Task<CajaDTO> GetUltimaCajaCerrada();
        public Task<decimal> GetTotalPedidosAbonados(int idCaja);
     public Task<List<CajaDTO>> GetCajasPorFechaInicio(DateTime fechaInicio);
        public Task<List<VentaConDetallesDTO>> GetVentasConDetallesPorCaja(int idCaja);
        public Task<(List<CajaDTO> Cajas, int TotalCount)> GetCajas(
    int pageNumber,
    int pageSize,
    string pSearch = "",
    DateTime? fechaInicio = null,
    DateTime? fechaFin = null);
    }
}