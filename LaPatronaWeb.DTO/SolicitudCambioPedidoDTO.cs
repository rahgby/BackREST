using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class SolicitudCambioPedidoDTO
    {
        public int IDSolicitud { get; set; }
        public int IDPedido { get; set; }
        public int Orden { get; set; }
        public int IDCambio { get; set; }
        public List<PedidoDTO> Cambio { get; set; }
        public DateTime FechaCreacion { get; set; }
        public bool Estado { get; set; }
        public string EstadoSolicitud { get; set; }

    }
}
