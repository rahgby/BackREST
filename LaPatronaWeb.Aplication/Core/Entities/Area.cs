using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Area
    {
        [Key]
        public int IdArea { get; set; }
        public string Nombre { get; set; }

        public bool Activo { get; set; } = true;
    }
}