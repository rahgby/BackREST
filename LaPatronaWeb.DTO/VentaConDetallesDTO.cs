using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class VentaConDetallesDTO
    {
        public VentaDTO Venta { get; set; }
        public string NombreUsuario { get; set; }
        public string NombreCliente { get; set; }
        public string NombreMesa { get; set; }
        public List<DetallePedidoDTO> Detalles { get; set; }
        public int? IdMesa { get; set; }
    }

}
