using System.Collections.Generic;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Models.Interfaces;

namespace EvernoteClone.Services.Interfaces;

public interface IDatabaseService
{
    /// <summary>Devuelve solo los elementos del usuario que ha iniciado sesión.</summary>
    Task<IReadOnlyList<T>> ReadOwnAsync<T>() where T : IHasId;

    /// <summary>Guarda el elemento y le asigna el identificador generado.</summary>
    Task InsertAsync<T>(T item) where T : IHasId;

    Task UpdateAsync<T>(T item) where T : IHasId;
}
