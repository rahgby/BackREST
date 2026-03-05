using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class  Sabores
    {
        [Key]
        public int IdSabor { get; set; }
        public string Nombre { get; set; }
        public int IdPlato { get; set; }
        public bool Estado {get;set;}
    }
}
