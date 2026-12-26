using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Models.Base;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.ViewModels.Commands;

namespace EvernoteClone.ViewModels;

public class NotesVm : ObservableObject
{
    private readonly IAuthenticationService _authentication;
    private readonly IDatabaseService _database;
    private readonly INoteContentStorage _contentStorage;
    private readonly ISpeechService _speech;
    private readonly TimeProvider _timeProvider;

    private NotebookVm? _selectedNotebook;
    private Note? _selectedNote;
    private bool _isContentLoaded;
    private string? _errorMessage;

    public NotesVm(
        IAuthenticationService authentication,
        IDatabaseService database,
        INoteContentStorage contentStorage,
        ISpeechService speech,
        TimeProvider timeProvider)
    {
        _authentication = authentication;
        _database = database;
        _contentStorage = contentStorage;
        _speech = speech;
        _timeProvider = timeProvider;

        NewNotebookCommand = new AsyncRelayCommand(() => TryAsync(CreateNotebookAsync));
        NewNoteCommand = new AsyncRelayCommand(() => TryAsync(CreateNoteAsync), () => SelectedNotebook is not null);
    }

    /// <summary>Avisa de que el editor debe mostrar el valor actual de <see cref="Content"/>.</summary>
    public event EventHandler? ContentChanged;

    public AsyncRelayCommand NewNotebookCommand { get; }
    public AsyncRelayCommand NewNoteCommand { get; }

    public ObservableCollection<NotebookVm> Notebooks { get; } = [];
    public ObservableCollection<Note> Notes { get; } = [];

    /// <summary>Contenido RTF de la nota seleccionada, o null si no tiene o todavía no se ha cargado.</summary>
    public byte[]? Content { get; private set; }

    public NotebookVm? SelectedNotebook
    {
        get => _selectedNotebook;
        set
        {
            if (!SetProperty(ref _selectedNotebook, value)) return;

            NewNoteCommand.NotifyCanExecuteChanged();
            _ = ShowNotesAsync(value);
        }
    }

    public Note? SelectedNote
    {
        get => _selectedNote;
        set
        {
            if (!SetProperty(ref _selectedNote, value)) return;

            _ = ShowNoteContentAsync(value);
        }
    }

    /// <summary>
    /// Indica si se puede editar y guardar. Es false mientras se carga la nota o si la carga falla,
    /// para no sustituir el contenido guardado por un editor vacío.
    /// </summary>
    public bool IsContentLoaded
    {
        get => _isContentLoaded;
        private set => SetProperty(ref _isContentLoaded, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public Task InitializeAsync()
    {
        return TryAsync(LoadNotebooksAsync);
    }

    public async Task SaveContentAsync(byte[] content)
    {
        if (SelectedNote is not { Id: { } noteId } note || !IsContentLoaded) return;

        await TryAsync(() => SaveNoteAsync(note, noteId, content));
    }

    public async Task<string?> DictateAsync()
    {
        string? text = null;
        await TryAsync(async () => text = await _speech.RecognizeAsync());
        return text;
    }

    private async Task CreateNotebookAsync()
    {
        var notebook = new Notebook { Name = "Notebook", UserId = _authentication.UserId };
        await _database.InsertAsync(notebook);

        Notebooks.Add(CreateNotebookVm(notebook));
    }

    private NotebookVm CreateNotebookVm(Notebook notebook)
    {
        return new NotebookVm(notebook, renamed => TryAsync(() => _database.UpdateAsync(renamed)));
    }

    private async Task CreateNoteAsync()
    {
        if (SelectedNotebook is not { Id: { } notebookId } notebook) return;

        var note = BuildNote(notebookId);
        await _database.InsertAsync(note);

        // El usuario puede haber elegido otro cuaderno durante el guardado.
        if (SelectedNotebook != notebook) return;

        Notes.Add(note);
    }

    private Note BuildNote(string notebookId)
    {
        var now = GetNow();

        return new Note
        {
            UserId = _authentication.UserId,
            NotebookId = notebookId,
            CreatedAt = now,
            UpdateAt = now,
            Title = $"Note for {now}"
        };
    }

    private DateTime GetNow()
    {
        return _timeProvider.GetLocalNow().LocalDateTime;
    }

    private async Task ShowNotesAsync(NotebookVm? notebook)
    {
        SelectedNote = null;
        Notes.Clear();

        if (notebook is null) return;

        await TryAsync(() => LoadNotesAsync(notebook));
    }

    private async Task LoadNotesAsync(NotebookVm notebook)
    {
        var notes = await _database.ReadOwnAsync<Note>();

        // El usuario puede haber elegido otro cuaderno durante la carga.
        if (SelectedNotebook != notebook) return;

        Notes.Clear();
        foreach (var note in notes.Where(note => note.NotebookId == notebook.Id))
        {
            Notes.Add(note);
        }
    }

    private async Task ShowNoteContentAsync(Note? note)
    {
        SetContent(null, isLoaded: false);

        if (note?.Id is not { } noteId) return;

        await TryAsync(() => LoadContentAsync(note, noteId));
    }

    private void SetContent(byte[]? content, bool isLoaded)
    {
        Content = content;
        ContentChanged?.Invoke(this, EventArgs.Empty);
        IsContentLoaded = isLoaded;
    }

    private async Task LoadContentAsync(Note note, string noteId)
    {
        var content = note.FileLocation is null ? null : await _contentStorage.LoadAsync(noteId);

        // El usuario puede haber elegido otra nota durante la carga.
        if (SelectedNote != note) return;

        SetContent(content, isLoaded: true);
    }

    private async Task LoadNotebooksAsync()
    {
        var notebooks = await _database.ReadOwnAsync<Notebook>();

        Notebooks.Clear();
        foreach (var notebook in notebooks)
        {
            Notebooks.Add(CreateNotebookVm(notebook));
        }
    }

    private async Task SaveNoteAsync(Note note, string noteId, byte[] content)
    {
        var updateAt = GetNow();
        var fileLocation = await _contentStorage.SaveAsync(noteId, content);
        await _database.UpdateAsync(CreateUpdatedCopy(note, updateAt, fileLocation));

        // La nota de la lista solo cambia cuando ambos guardados han terminado bien.
        note.FileLocation = fileLocation;
        note.UpdateAt = updateAt;
    }

    private static Note CreateUpdatedCopy(Note note, DateTime updateAt, string fileLocation)
    {
        return new Note
        {
            Id = note.Id,
            UserId = note.UserId,
            NotebookId = note.NotebookId,
            Title = note.Title,
            CreatedAt = note.CreatedAt,
            UpdateAt = updateAt,
            FileLocation = fileLocation
        };
    }

    /// <summary>Ejecuta la operación, muestra el error si falla un servicio e indica si ha terminado bien.</summary>
    private async Task<bool> TryAsync(Func<Task> operation)
    {
        ErrorMessage = null;

        try
        {
            await operation();
            return true;
        }
        catch (ServiceException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
    }
}
