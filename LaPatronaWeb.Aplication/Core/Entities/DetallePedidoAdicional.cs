
using System.ComponentModel.DataAnnotations;


namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class DetallePedidoAdicional
    {
        [Key]
        public int IdDetallePedidoAdicional {get; set;}
        public int Cantidad {get;set;}
        public int IdDetallePedido{get;set;}
        public int IdAdicional{get;set;}
        
    }
}