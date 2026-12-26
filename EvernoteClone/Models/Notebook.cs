using EvernoteClone.Models.Interfaces;

namespace EvernoteClone.Models;

public class Notebook : IHasId
{
    public string? Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
