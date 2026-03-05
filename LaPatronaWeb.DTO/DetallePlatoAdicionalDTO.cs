using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class DetalleAdicionalPlatoDTO
    {
        public int IDDetalle {get; set;}
        public int IDPlato {get; set;}
        public int IDAdicional {get; set;}
        public decimal Precio { get; set; }
        public string ? Nombre { get; set; }

        
    


    }
}