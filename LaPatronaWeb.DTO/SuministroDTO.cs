using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class SuministroDTO
    {
        public int IDSuministro { get; set; }
        public string Nombre { get; set; }
        public bool Estado { get; set; }
        public int Stock { get; set; }
        public string Unidad { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEliminado{ get; set; }
        public int IDCategoria { get; set; }
        public string Categoria { get; set; }


    }
}
