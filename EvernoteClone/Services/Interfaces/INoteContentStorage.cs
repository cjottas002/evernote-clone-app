using System.Threading.Tasks;

namespace EvernoteClone.Services.Interfaces;

public interface INoteContentStorage
{
    /// <summary>Guarda el contenido, sustituye el anterior y devuelve su ubicación.</summary>
    Task<string> SaveAsync(string noteId, byte[] content);

    Task<byte[]> LoadAsync(string noteId);
}
