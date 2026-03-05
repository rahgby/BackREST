using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
  public class FiltroEstadisticasDTO
    {
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public int? IdCategoria { get; set; }
        public string TipoOrdenamiento { get; set; } // "cantidad" o "monto"
        public int Top { get; set; } = 10;
    }
}
