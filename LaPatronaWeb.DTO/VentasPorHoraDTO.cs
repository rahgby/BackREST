using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.DTO
{

public class VentasPorHoraDTO
{
    public DateTime Fecha { get; set; }
    public int Hora { get; set; }
    public string HoraFormato { get; set; } = string.Empty;
    public int TotalComandas { get; set; }
    public decimal TotalVentas { get; set; }
    public List<DetalleVentaHoraDTO> Detalles { get; set; } = new List<DetalleVentaHoraDTO>();
}}