
namespace LaPatronaWeb.DTO
{
    public class DetallePedidoAdicionalDTO
    {
        public int IDDetallePedidoAdicional {get; set;}
        public int Cantidad {get;set;}
        public int IDDetallePedido{get;set;}
        public int IDAdicional{get;set;}
        public string Adicional{get;set;}
        public decimal Precio {get;set;}
    }
}
