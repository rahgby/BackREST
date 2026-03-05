using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class CategoriaPlato
    {
        [Key]
        public int IdCategoriaPlato {get; set;}
        public string Nombre {get; set;}
        
    }
}
 