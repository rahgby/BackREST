using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class SaboresDTO
    {
        public int IDSabor { get; set; }
        public string Nombre { get; set; }
        public int IDPlato { get; set; }
        public string Plato {get;set;}
        public bool Estado {get;set;}
    }
}
