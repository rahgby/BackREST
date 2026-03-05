using LaPatronaWeb.Aplication.Core.Entities;
using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IVentaRepository
    {
        public Task<List<ReporteVentasPorCategoriaDTO>> GetPlatosYAdicionalesVendidosPorCajaActual(
            DateTime? fechaInicio = null,
            DateTime? fechaFin = null);
        public Task<List<VentaDTO>> getList(string pSearch = "");
        public Task<List<VentaDTO>> getAllList(string pSearch = "");
        public Task<VentaDTO> getById(int pId);
        public Task<ResponseCommonDTO> saveItem(VentaDTO pItem);
        public Task<ResponseCommonDTO> updateItem(VentaDTO pItem);
        public Task<ResponseCommonDTO> deleteItem(int pId);
        Task<List<TotalPorMetodoDTO>> GetTotalesPorCajaAsync(int idCaja);

        public Task<List<PedidoDTO>> GetPedidosPorVenta(int idVenta);
        public Task<int> GetTotalVentasPorCaja(int idCaja);
        public Task<Dictionary<string, decimal>> GetTotalesCajasActualYAnteriorAsync();
        
        



        public Task<ResponseCommonDTO> FinalizarCobroAsync(FinalizarCobroDTO input);
        public Task<(List<VentaDTO> Ventas, int TotalCount)> GetVentas(
    int pageNumber = 1, 
    int pageSize = 10, 
    string pSearch = "",
    DateTime? fechaInicio = null,
    DateTime? fechaFin = null, int? idCaja = null);

       public Task<List<ProductoMasVendidoDTO>> GetTop10ProductosMasVendidos(DateTime? fechaInicio, DateTime? fechaFin);
public Task<List<PersonalMasProductivoDTO>> GetPersonalMasProductivo(
        DateTime? fechaInicio = null, 
        DateTime? fechaFin = null);

        public Task<List<PersonalVentasDTO>> GetPersonalPorVentas(FiltroEstadisticasDTO filtro);
         public Task<List<PersonalVentasDTO>> GetPersonalPorMontoVentas(FiltroEstadisticasDTO filtro);
         public Task<List<PersonalVentasDTO>> GetPersonalPorCategoria(FiltroEstadisticasDTO filtro);
        public Task<EstadisticasVentasDTO> GetEstadisticasPlatos(FiltroEstadisticasDTO filtro);
        public Task<List<PlatoVentasDTO>> GetPlatosPorCategoria(FiltroEstadisticasDTO filtro);
        public Task<List<VentasPorHoraDTO>> GetVentasPorHora(FiltroEstadisticasDTO filtro);
public Task<List<VentaDTO>> GetVentasByCajaActual();
    }

   
    
}
