using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class DetallePedido
    {
        [Key]
        public int IdDetallePedido {get; set;}
        public int Cantidad {get;set;}
        public decimal Subtotal {get;set;}
        public string? Comentario {get;set;}
        public int IdPedido{get;set;}
        public int IdPlato{get;set;}
        public int? IdPromocion{get;set;}
        public int? IdSabor{get;set;}
        public string? TipoPapas {get;set;}
        
    }
}