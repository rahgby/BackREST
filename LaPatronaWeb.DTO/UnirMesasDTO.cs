
namespace LaPatronaWeb.DTO
{
public class UnirMesasDTO {
    public int IdMesaPrincipal { get; set; } // La que quedará como "Cabeza"
    public List<int> IdsMesasAUnir { get; set; } // Las que serán absorbidas
}


public class DividirMesasDTO {
    public int IdMesaPrincipal { get; set; } // El ID del grupo a disolver
}



}