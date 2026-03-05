using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
namespace LaPatronaWeb.Aplication.Core.Entities
{
    [Table("Ventas")]

    public class Venta
    {
        [Key]
        public int IdVenta { get; set; }
        public int Correlativo { get; set; }
        public bool Estado { get; set; }
        public decimal Total { get; set; }
        public string? MetodoPago { get; set; }
        public string BoletaFactura { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaAbonado { get; set; }

        public bool IsDelivery { get; set; }

        public decimal? Descuento { get; set; }

        public decimal? PrecioDelivery { get; set; }
    
        public int? IdCaja { get; set; }
    }
}
