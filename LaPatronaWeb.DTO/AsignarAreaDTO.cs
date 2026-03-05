namespace LaPatronaWeb.DTO
{
public class AsignarAreaDTO
{
    public int IdUsuario { get; set; }
    public List<int> AreaIds { get; set; } = new();
}
}