using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class DetallePlatoAdicional
    {
        [Key]
        public int IdDetalle {get; set;}
        public int IdPlato {get; set;}
        public int IdAdicional {get; set;}

    }
}
 