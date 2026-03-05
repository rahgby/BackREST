using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
public class PersonalVentasDTO
    {
        public int IdUsuario { get; set; }
        public string NombreMesero { get; set; }
        public int TotalComandas { get; set; }
        public decimal TotalVentas { get; set; }
        public int TotalPlatosVendidos { get; set; }
    }
}