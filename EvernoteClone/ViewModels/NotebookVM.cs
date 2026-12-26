using System;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Models.Base;
using EvernoteClone.ViewModels.Commands;

namespace EvernoteClone.ViewModels;

/// <summary>Cuaderno de la lista, con su propio estado de edición del nombre.</summary>
public class NotebookVm : ObservableObject
{
    private readonly Notebook _notebook;
    private readonly Func<Notebook, Task<bool>> _saveAsync;

    private string _name;
    private bool _isEditing;

    /// <param name="notebook">Cuaderno que se muestra.</param>
    /// <param name="saveAsync">Guarda el cuaderno e indica si se ha podido completar.</param>
    public NotebookVm(Notebook notebook, Func<Notebook, Task<bool>> saveAsync)
    {
        _notebook = notebook;
        _saveAsync = saveAsync;
        _name = notebook.Name;

        StartEditingCommand = new RelayCommand(() => IsEditing = true);
        EndEditingCommand = new AsyncRelayCommand(EndEditingAsync);
    }

    public RelayCommand StartEditingCommand { get; }
    public AsyncRelayCommand EndEditingCommand { get; }

    public string? Id => _notebook.Id;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public bool IsEditing
    {
        get => _isEditing;
        private set => SetProperty(ref _isEditing, value);
    }

    private async Task EndEditingAsync()
    {
        // Al confirmar con Intro, el cuadro también pierde el foco y llega una segunda llamada.
        if (!IsEditing) return;

        IsEditing = false;

        var newName = Name.Trim();
        if (IsNewName(newName))
            await RenameAsync(newName);

        // Muestra el nombre guardado, que es el anterior si no se ha podido cambiar.
        Name = _notebook.Name;
    }

    private bool IsNewName(string name)
    {
        return name.Length > 0 && name != _notebook.Name;
    }

    private async Task RenameAsync(string newName)
    {
        var renamed = new Notebook { Id = _notebook.Id, UserId = _notebook.UserId, Name = newName };
        if (!await _saveAsync(renamed)) return;

        _notebook.Name = newName;
    }
}
