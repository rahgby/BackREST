
using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Mesa
    {
        [Key]
        public int IdMesa {get; set;}
        public string Nombre  {get; set;}
        public bool Estado {get;set;}
        public int? IdUsuario {get;set;}
        public int? IdArea {get;set;}
        public bool Habilitado {get;set;}
        public bool? Reservado {get;set;}

        public int? IdMesaPadre { get; set; }
        public decimal? Total {get;set;}       
    }
}
 