
namespace LaPatronaWeb.DTO
{
    public class DetallePedidoDTO
    {
        public int IDDetallePedido {get; set;}
        public int Cantidad {get;set;}
        public decimal Subtotal {get;set;}
        public string? Comentario {get;set;}
        public int IDPedido{get;set;}
        public int IDPlato{get;set;}
        public string? Plato{get;set;}
        public decimal Precio{get;set;}
        public int? IDPromocion{get;set;}
        public decimal? Descuento {get;set;}
        public string? Promocion{get;set;}
        public int? IdSabor{get;set;}
        public string? Sabor {get;set;}
        public string? TipoPapas {get;set;}
        public List<DetallePedidoAdicionalDTO>? DetallePedidoAdicional { get; set; }

    }
}
