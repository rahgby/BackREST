

namespace LaPatronaWeb.DTO
{
    public class AreaMapaDTO
    {
        public int IdArea { get; set; }
        public string NombreArea { get; set; }
        public List<MesaMapaDTO> Mesas { get; set; } = new List<MesaMapaDTO>();
    }

}