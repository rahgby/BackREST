using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class VentaDTO
    {
        public int IdVenta { get; set; }
        public int Correlativo { get; set; }
        public bool Estado { get; set; }
        public decimal Total { get; set; }
            public decimal? Descuento { get; set; }

    public decimal? PrecioDelivery { get; set; }
        public string MetodoPago { get; set; }
        public string BoletaFactura { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaAbonado { get; set; }



        public bool EsCajaActual { get; set; }
        public int? IdCaja { get; set; }

        public bool IsDelivery { get; set; }

        public List<DetalleVentaPedidoDTO>? DetalleVentaPedido { get; set; }

        public List<DetalleVentaPagoDTO>? DetalleVentaPago { get; set; }
    }

    public class FinalizarCobroDTO
{
    public decimal TotalParcial { get; set; }
    public decimal Vuelto { get; set; }
    public string BoletaFactura { get; set; } = "";
    public DateTime FechaRegistro { get; set; } 
    public int IdCaja { get; set; }
    public int? IdMesa { get; set; }

    
    public decimal? Descuento { get; set; }

    public decimal? PrecioDelivery { get; set; }

    public List<int> IdsPedidos { get; set; } = new();
    public List<MetodoPagoDetalleDTO> DetallesPago { get; set; } = new();
    
    // NUEVO: Campo OPCIONAL para la propina
    public decimal? MontoPropina { get; set; } = null;
}

    public class MetodoPagoDetalleDTO
    {
        public string Metodo { get; set; }
        public decimal Monto { get; set; }
    }
}
