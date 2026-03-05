using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
   
    public class DetalleVentaPago
    {
        [Key]
        public int IdDetalleVentaPago { get; set; }

        public int IdVenta { get; set; }

        public string MetodoPago { get; set; } // EFECTIVO, TARJETA, YAPE, PLIN

        public decimal Monto { get; set; }

        public int IdCaja { get; set; }

        public DateTime FechaRegistro { get; set; }

    }
}