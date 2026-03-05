namespace LaPatronaWeb.DTO
{
    public class ResumenCuentaDTO
    {
        public int IdMesa { get; set; }
        public string NombreMesa { get; set; }
        public decimal TotalGeneral { get; set; }
        
        // Semáforo de seguridad
        public bool TienePedidosEnCocina { get; set; }
        public string MensajeAlerta { get; set; }

        public List<PedidoPorCobrarDTO> Pedidos { get; set; }
    }

    public class PedidoPorCobrarDTO
    {
        public int IdPedido { get; set; }
        public string NombreCliente { get; set; }
        public decimal TotalPedido { get; set; } // Viene directo de Pedido.Monto
        public string Estado { get; set; }
        public DateTime FechaRegistro { get; set; }
        public bool EsAdicional { get; set; }
        public int? IdPedidoPadre { get; set; }

        // Reutilizamos tu DTO existente que ya tiene todo (sabor, papas, etc.)
        public List<DetallePedidoDTO> Items { get; set; } 
    }
}