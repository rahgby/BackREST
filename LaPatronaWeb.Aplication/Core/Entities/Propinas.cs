using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Propinas
    {
        [Key]
        public int IdPropina { get; set; }
        public int IdUsuario { get; set; }
        public decimal MontoPropina { get; set; }
        public DateTime FechaPropina { get; set; }
        public int? IdPedido { get; set; }  
        public bool Estado { get; set; }  

            }
}