using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
 public class EstadisticasVentasDTO
    {
        public int TotalPlatosVendidos { get; set; }
        public decimal MontoTotalPlatos { get; set; }
        public List<PlatoVentasDTO> PlatosMasVendidos { get; set; }
    }
}
