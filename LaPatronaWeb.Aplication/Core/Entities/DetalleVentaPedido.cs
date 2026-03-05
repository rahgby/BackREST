using System.ComponentModel.DataAnnotations;

namespace LaPatronaWeb.Aplication.Core.Entities
{
    public class DetalleVentaPedido
    {
       
       [Key]
        public int IdDetalleVentaPedido { get; set; }

        public int IdVenta { get; set; }

        public int IdPedido { get; set; }

    }
}