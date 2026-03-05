using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class HistorialSueldos
    {
        [Key]
        public int IdHistorial { get; set; }
        public int IdUsuario { get; set; }
        public decimal TotalPropinas { get; set; }
        public decimal Bonos { get; set; }
        public decimal Descuentos { get; set; }
        public decimal SueldoNeto { get; set; }
        public DateTime FechaCalculo { get; set; }
    }
}
