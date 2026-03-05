using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{
 public class ReporteVentasPorCategoriaDTO
{
    public string Categoria { get; set; }
    public int IdCategoria { get; set; }
    public int TotalItems { get; set; }
    public decimal TotalVendido { get; set; }
    public List<ItemVendidoDTO> Items { get; set; }
}

}