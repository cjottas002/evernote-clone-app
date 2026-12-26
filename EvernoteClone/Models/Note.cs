using System;
using EvernoteClone.Models.Base;
using EvernoteClone.Models.Interfaces;

namespace EvernoteClone.Models;

public class Note : ObservableObject, IHasId
{
    private DateTime _updateAt;

    public string? Id { get; set; }

    /// <summary>Propietario de la nota. Las reglas de Firebase lo usan para limitar el acceso.</summary>
    public string UserId { get; set; } = string.Empty;

    public string NotebookId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public DateTime UpdateAt
    {
        get => _updateAt;
        set => SetProperty(ref _updateAt, value);
    }

    public string? FileLocation { get; set; }
}
