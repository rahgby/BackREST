using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class CajaResumenDTO
    {
        public CajaDTO Caja { get; set; }
        public List<VentaConDetallesDTO> Ventas { get; set; }
        public int TotalVentas { get; set; }
        public decimal TotalMonto { get; set; }
        public Dictionary<string, decimal> TotalPorMetodoPago { get; set; }
    }
}
