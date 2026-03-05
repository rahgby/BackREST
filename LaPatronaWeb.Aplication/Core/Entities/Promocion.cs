using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Promocion
    {
        [Key]
        public int IdPromocion {get; set;}
        public bool Estado {get;set;}
        public string Nombre {get;set;}
        public bool Habilitado{get;set;}
        public string Descripcion {get;set;}
        public decimal Descuento {get;set;}
        public DateTime FechaRegistro {get;set;}
        public DateTime? FechaEliminado {get;set;}
        
    }
}
 