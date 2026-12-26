using System.Threading.Tasks;
using EvernoteClone.Models;

namespace EvernoteClone.Services.Interfaces;

public interface IAuthenticationService
{
    /// <summary>Identificador del usuario que ha iniciado sesión.</summary>
    string UserId { get; }

    Task LoginAsync(User user);
    Task RegisterAsync(User user);

    /// <summary>Devuelve un token vigente y lo renueva si está a punto de caducar.</summary>
    Task<string> GetIdTokenAsync();
}
