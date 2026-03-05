using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
    public class ItemVendidoDTO
{
    public int IdItem { get; set; }
    public string NombreItem { get; set; }
    public string TipoItem { get; set; } // "PLATO" o "ADICIONAL"
    public int Cantidad { get; set; }
    public decimal MontoUnitario { get; set; }
    public decimal MontoTotal { get; set; }
}
}
