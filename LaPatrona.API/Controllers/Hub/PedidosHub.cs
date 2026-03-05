using Microsoft.AspNetCore.SignalR;
using LaPatronaWeb.DTO;  // Asegúrate que este namespace sea correcto para tu PedidoDTO

namespace LaPatrona.API.Controllers.Hubs
{
    public class PedidosHub : Hub
    {
        public async Task NotificarNuevoPedido(PedidoDTO pedido)  // Cambié 'Pedido' a 'PedidoDTO'
        {
            await Clients.All.SendAsync("RecibirNuevoPedido", pedido);
        }
    }
}