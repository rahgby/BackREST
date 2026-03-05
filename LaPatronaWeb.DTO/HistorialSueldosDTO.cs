using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class HistorialSueldosDTO
    {
        public int IdHistorial { get; set; }
        public int IdUsuario { get; set; }
        public decimal? Sueldo { get; set; }
        public decimal TotalPropinas { get; set; }
        public decimal Bonos { get; set; }
        public decimal Descuentos { get; set; }
        public decimal SueldoNeto { get; set; }
        public DateTime FechaCalculo { get; set; }
        public string Usuario {get;set;}

    }
}
