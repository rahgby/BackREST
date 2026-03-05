
namespace LaPatronaWeb.DTO
{
    public class MesaMapaDTO
{
    public int IdMesa { get; set; }
    public string Nombre { get; set; }
    
    public string EstadoMapa { get; set; } 
    // Opcional pero útil: saber qué usuario (mesero) la tiene asignada o abrió
    public string MeseroAsignado { get; set; } 
}

public class MesaCardDTO
{
    public int IdMesa { get; set; }
    public string NombreMesa { get; set; }
    public decimal TotalCalculado { get; set; } // <--- Calculado en tiempo real
    public bool TienePedidosEnCocina { get; set; } // Semáforo
    public string HoraInicio { get; set; } // "14:30" (Visual)
    public int CantidadPedidos { get; set; } // "Ronda 3"
}

}
