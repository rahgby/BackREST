using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class DetalleVentaHoraDTO
{
    public int IdVenta { get; set; }
    public int IdPedido { get; set; }
    public string MetodoPago { get; set; }
    public DateTime FechaRegistro { get; set; }
    public decimal TotalOriginal { get; set; } // Total almacenado en la base de datos
    public decimal TotalCalculado { get; set; } // Total calculado (platos + comisión tarjeta)
    public decimal TotalPlatos { get; set; } // Total solo de platos
    public bool EsTarjeta { get; set; } // Indica si es pago con tarjeta
    public decimal ComisionTarjeta { get; set; } // Monto de comisión por tarjeta
    public int CantidadPlatos { get; set; } // Cantidad total de platos
    public int CantidadTiposPlatos { get; set; } // Cantidad de tipos de platos diferentes
}
}