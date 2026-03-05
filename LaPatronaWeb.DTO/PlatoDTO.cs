using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class PlatoDTO
   {
        public int IDPlato { get; set; }
        public string Nombre { get; set; }

        public string? Descripcion {get;set;}

        public bool Estado { get; set; }
        public int Stock { get; set; }
        public decimal Precio { get; set; }

        public string ImgRuta { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEliminado{ get; set; }
        public int IDCategoria { get; set; }
        public string Categoria { get; set; }
        public List<DetalleAdicionalPlatoDTO>? DetalleAdicional { get; set; }
        public List <SaboresDTO>? DetalleSabores {get; set;}

    
    }
}
