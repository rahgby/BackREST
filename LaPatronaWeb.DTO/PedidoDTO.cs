using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class PedidoDTO
    {
        public int IDPedido {get; set;}
        public bool Estado {get;set;}
        public string EstadoPedido{get;set;}
        public decimal Monto {get;set;}
        public DateTime FechaRegistro {get;set;}
        public DateTime? FechaEliminado {get;set;}
        public DateTime UltModificacion {get;set;}
        public int IDUsuario {get;set;}
        public string? Usuario {get;set;}
        public int? IDCliente {get;set;}
         public string? DocumentoCliente { get; set; }
    public string? TipoDocCliente { get; set; }
        public string? Cliente {get;set;}
        public string? nombreCliente{get;set;}
        public int? IDMesa {get;set;}
        public string? Mesa{get;set;}

        public bool IsDelivery { get; set; } = false;

          public int? IdPedidoPadre {get;set;}


      public bool EsAdicional { get; set; } = false;
        public List<DetallePedidoDTO>? DetallePedido { get; set; }

    }
   public class RecuentoPlatosEnviadosDTO
{
    public string NombrePlato { get; set; }
    public int CantidadTotal { get; set; }
    public string Sabor { get; set; }  // Opcional para diferenciar sabores
    public string TipoPapas { get; set; }  // Opcional para diferenciar tipos
}
}
