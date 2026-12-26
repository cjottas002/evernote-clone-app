using System.Threading.Tasks;

namespace EvernoteClone.Services.Interfaces;

public interface ISpeechService
{
    /// <summary>Escucha una frase y devuelve su texto, o null si no se reconoce ninguna.</summary>
    Task<string?> RecognizeAsync();
}
