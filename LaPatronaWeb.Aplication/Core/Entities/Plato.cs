using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Plato
    {
        [Key]
       public int IdPlato { get; set; }
        public string Nombre { get; set; }

         public string? Descripcion {get;set;}
        public bool Estado { get; set; }
        public decimal Precio { get; set; }
        public int Stock { get; set; }
        public string ImgRuta { get; set; }
        public DateTime FechaRegistro { get; set; }
        public DateTime? FechaEliminado { get; set; }
        public int IdCategoriaPlato { get; set; }


    }
}
