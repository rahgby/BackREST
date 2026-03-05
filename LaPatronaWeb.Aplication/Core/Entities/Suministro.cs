using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class  Suministro
    {
        [Key]
        public int IdSuministro { get; set; }
        public string Nombre { get; set; }
        public bool Estado { get; set; }
        public int Stock { get; set; }
        public string Unidad { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEliminado { get; set; }
        public int IdCategoria { get; set; }
    }
}
