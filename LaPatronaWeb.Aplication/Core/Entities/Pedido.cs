
using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class Pedido
    {
        [Key]
        public int IdPedido {get; set;}
        public bool Estado {get;set;}
        public string EstadoPedido{get;set;}
        public decimal Monto {get;set;}
        public DateTime FechaRegistro {get;set;}
        public DateTime? FechaEliminado {get;set;}
        public  DateTime UltModificacion {get;set;}
        public int IdUsuario {get;set;}
        public int? IdCliente {get;set;}
        public string nombreCliente{get;set;}
        public int? IdMesa{get;set;}

        public int? IdPedidoPadre {get;set;}

        

      public bool EsAdicional { get; set; } = false;


        public bool IsDelivery { get; set; } = false;
        
    }
}
 