using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
 public class PlatoVentasDTO
    {
        public int IdPlato { get; set; }
        public string NombrePlato { get; set; }
        public string Categoria { get; set; }
        public int IdCategoria { get; set; }
        public int CantidadVendida { get; set; }
        public decimal TotalVendido { get; set; }
    }
}