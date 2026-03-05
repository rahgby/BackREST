namespace LaPatronaWeb.DTO
{
public class DeliveryPagadoRequestDTO
{
    // Reutilizas tu DTO de creación
    public PedidoDTO Pedido { get; set; } 
    
    // Reutilizas tu DTO de cobro
    public FinalizarCobroDTO Cobro { get; set; } 
}

}