using LaPatronaWeb.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LaPatronaWeb.Aplication.Core.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<List<UsuarioDTO>> getAllList(string pSearch = "");
        Task<List<UsuarioDTO>> getList(string pSearch = "");
        Task<List<UsuarioDTO>> getInactivosList(string pSearch = "");
        Task<UsuarioDTO> getById(int pId);
        Task<ResponseCommonDTO> updateItem(UsuarioDTO pItem);
        Task<ResponseCommonDTO> deleteItem(int pId, int idUsuarioInt, string ipOrigen);
        Task<ResponseCommonDTO> saveItem(UsuarioDTO pItem);
        Task<ResponseCommonDTO> RecuperarUsuario(int pId);
        Task<List<UsuarioDTO>> getUsuariosPorRolActivos(int idRol);
        //Task<List<UsuarioDTO>> getUsuariosPorAreaActivos(int idArea); // Nuevo método
        Task<List<UsuarioDTO>> getUsuariosPorDiaActivos(int idDia); // Nuevo método
        Task<UsuarioDTO> ValidarLogin(string codigo, string password);

        Task<string?> GetRolByUsuarioId(int usuarioId);
    }
}
