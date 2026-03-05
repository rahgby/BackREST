using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class PropinasDTO
    {
        public int IDPropina { get; set; }
        public int IDUsuario { get; set; }
        public decimal MontoPropina { get; set; }
        public DateTime FechaPropina { get; set; }
        public string Usuario {get;set;}
        public int? IDPedido { get; set; } 
        public bool Estado { get; set; }

    }
}
