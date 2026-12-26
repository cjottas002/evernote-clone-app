using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.Tests._Shared;
using EvernoteClone.ViewModels;
using Moq;
using Xunit;

namespace EvernoteClone.Tests.ViewModels;

public class NotesVmTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 2, 10, 0, 0, TimeSpan.Zero);

    private readonly Mock<IDatabaseService> _database = new();
    private readonly Mock<INoteContentStorage> _storage = new();
    private readonly Mock<ISpeechService> _speech = new();
    private readonly NotesVm _viewModel;

    public NotesVmTests()
    {
        var authentication = new Mock<IAuthenticationService>();
        authentication.Setup(a => a.UserId).Returns("u1");

        SetupNotebooks("n1", "n2");
        SetupNotes(CreateNote("a", "n1"), CreateNote("b", "n1"), CreateNote("c", "n2"));

        _viewModel = new NotesVm(authentication.Object, _database.Object, _storage.Object, _speech.Object,
            new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task InitializeAsyncLoadsNotebooks()
    {
        // Arrange: La base contiene dos cuadernos del usuario.

        // Act: Se inicializa la ventana después del login.
        await _viewModel.InitializeAsync();

        // Assert: Se muestran ambos.
        Assert.Equal(["n1", "n2"], _viewModel.Notebooks.Select(n => n.Id));
    }

    [Fact]
    public async Task InitializeAsyncWhenDatabaseFailsShowsError()
    {
        // Arrange: La base de datos no responde.
        _database.Setup(d => d.ReadOwnAsync<Notebook>()).ThrowsAsync(new ServiceException("Offline"));

        // Act: Se inicializa la ventana.
        await _viewModel.InitializeAsync();

        // Assert: Se muestra el error sin interrumpir la aplicación.
        Assert.Equal("Offline", _viewModel.ErrorMessage);
        Assert.Empty(_viewModel.Notebooks);
    }

    [Fact]
    public async Task NewNotebookCommandAddsOwnNotebook()
    {
        // Arrange: Se parte de la lista vacía.

        // Act: Se crea un cuaderno.
        await _viewModel.NewNotebookCommand.ExecuteAsync();

        // Assert: Se guarda con el usuario actual y aparece en la lista.
        _database.Verify(d => d.InsertAsync(It.Is<Notebook>(n => n.UserId == "u1")), Times.Once);
        Assert.Single(_viewModel.Notebooks);
    }

    [Fact]
    public async Task SelectedNotebookShowsOnlyItsNotes()
    {
        // Arrange: Hay notas en dos cuadernos.
        await _viewModel.InitializeAsync();

        // Act: Se elige el primero.
        _viewModel.SelectedNotebook = _viewModel.Notebooks[0];

        // Assert: Solo aparecen sus notas.
        Assert.Equal(["a", "b"], _viewModel.Notes.Select(n => n.Id));
    }

    [Fact]
    public async Task SelectedNotebookChangedDuringLoadIgnoresOldResult()
    {
        // Arrange: La carga del primer cuaderno queda pendiente y la del segundo termina antes.
        await _viewModel.InitializeAsync();
        var slowLoad = new TaskCompletionSource<IReadOnlyList<Note>>();
        IReadOnlyList<Note> notes = [CreateNote("a", "n1"), CreateNote("c", "n2")];
        _database.SetupSequence(d => d.ReadOwnAsync<Note>()).Returns(slowLoad.Task).ReturnsAsync(notes);

        // Act: Se cambia de cuaderno antes de recibir la primera respuesta.
        _viewModel.SelectedNotebook = _viewModel.Notebooks[0];
        _viewModel.SelectedNotebook = _viewModel.Notebooks[1];
        slowLoad.SetResult(notes);

        // Assert: Se mantienen las notas del cuaderno elegido en último lugar.
        Assert.Equal(["c"], _viewModel.Notes.Select(n => n.Id));
    }

    [Fact]
    public async Task NewNoteCommandRequiresNotebookAndAddsOwnNote()
    {
        // Arrange: Se comprueba el comando antes de elegir el cuaderno.
        await _viewModel.InitializeAsync();
        var canExecuteWithoutNotebook = _viewModel.NewNoteCommand.CanExecute(null);
        _viewModel.SelectedNotebook = _viewModel.Notebooks[0];

        // Act: Se crea una nota en el cuaderno elegido.
        await _viewModel.NewNoteCommand.ExecuteAsync();

        // Assert: La nota pertenece al usuario y al cuaderno, y se añade a la lista.
        Assert.False(canExecuteWithoutNotebook);
        _database.Verify(d => d.InsertAsync(It.Is<Note>(n =>
            n.UserId == "u1" && n.NotebookId == "n1" && n.CreatedAt == Now.LocalDateTime)), Times.Once);
        Assert.Equal(3, _viewModel.Notes.Count);
    }

    [Fact]
    public void SelectedNoteWithoutContentAllowsEditing()
    {
        // Arrange: La nota nunca se ha guardado en el almacenamiento.
        var note = CreateNote("a", "n1", hasContent: false);

        // Act: Se selecciona.
        _viewModel.SelectedNote = note;

        // Assert: El editor queda vacío y disponible sin intentar la descarga.
        Assert.Null(_viewModel.Content);
        Assert.True(_viewModel.IsContentLoaded);
        _storage.Verify(s => s.LoadAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void SelectedNoteWithContentLoadsIt()
    {
        // Arrange: La nota tiene contenido guardado y se anota lo que recibe el editor.
        _storage.Setup(s => s.LoadAsync("a")).ReturnsAsync([1, 2]);
        var shown = new List<byte[]?>();
        _viewModel.ContentChanged += (_, _) => shown.Add(_viewModel.Content);

        // Act: Se selecciona.
        _viewModel.SelectedNote = CreateNote("a", "n1");

        // Assert: El editor se vacía primero y después recibe el contenido.
        Assert.Equal([null, [1, 2]], shown);
        Assert.True(_viewModel.IsContentLoaded);
    }

    [Fact]
    public async Task SelectedNoteWhenLoadFailsPreventsOverwriting()
    {
        // Arrange: El contenido existe, pero no se puede descargar.
        _storage.Setup(s => s.LoadAsync("a")).ThrowsAsync(new ServiceException("Offline"));
        _viewModel.SelectedNote = CreateNote("a", "n1");

        // Act: Se intenta guardar el editor, que está vacío.
        await _viewModel.SaveContentAsync([]);

        // Assert: Se muestra el error y no se sustituye el contenido guardado.
        Assert.Equal("Offline", _viewModel.ErrorMessage);
        Assert.False(_viewModel.IsContentLoaded);
        _storage.Verify(s => s.SaveAsync(It.IsAny<string>(), It.IsAny<byte[]>()), Times.Never);
    }

    [Fact]
    public void SelectedNoteChangedDuringLoadIgnoresOldContent()
    {
        // Arrange: La descarga de la primera nota tarda más que la de la segunda.
        var slowLoad = new TaskCompletionSource<byte[]>();
        _storage.Setup(s => s.LoadAsync("a")).Returns(slowLoad.Task);
        _storage.Setup(s => s.LoadAsync("b")).ReturnsAsync([2]);

        // Act: Se cambia de nota antes de recibir la primera.
        _viewModel.SelectedNote = CreateNote("a", "n1");
        _viewModel.SelectedNote = CreateNote("b", "n1");
        slowLoad.SetResult([1]);

        // Assert: Se mantiene el contenido de la nota elegida en último lugar.
        Assert.Equal([2], _viewModel.Content);
    }

    [Fact]
    public async Task SaveContentAsyncStoresContentAndUpdatesNote()
    {
        // Arrange: Se edita una nota que todavía no tiene contenido.
        byte[] content = [1, 2, 3];
        var note = CreateNote("a", "n1", hasContent: false);
        _storage.Setup(s => s.SaveAsync("a", content)).ReturnsAsync("https://storage/a.rtf");
        _viewModel.SelectedNote = note;

        // Act: Se guarda.
        await _viewModel.SaveContentAsync(content);

        // Assert: La base recibe la nota completa, con la ubicación y la fecha nuevas, y la lista las refleja.
        _database.Verify(d => d.UpdateAsync(It.Is<Note>(n =>
            n.Id == "a" && n.UserId == "u1" && n.NotebookId == "n1" && n.Title == note.Title
            && n.CreatedAt == note.CreatedAt && n.UpdateAt == Now.LocalDateTime
            && n.FileLocation == "https://storage/a.rtf")), Times.Once);
        Assert.Equal(Now.LocalDateTime, note.UpdateAt);
        Assert.Equal("https://storage/a.rtf", note.FileLocation);
    }

    [Fact]
    public async Task SaveContentAsyncWithoutSelectedNoteDoesNothing()
    {
        // Arrange: No hay ninguna nota seleccionada.

        // Act: Se intenta guardar.
        await _viewModel.SaveContentAsync([1]);

        // Assert: No se llama a ningún servicio.
        _storage.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task SaveContentAsyncWhenStorageFailsKeepsNoteUnchanged()
    {
        // Arrange: El almacenamiento rechaza el guardado.
        var note = CreateNote("a", "n1", hasContent: false);
        var originalUpdate = note.UpdateAt;
        _storage.Setup(s => s.SaveAsync("a", It.IsAny<byte[]>())).ThrowsAsync(new ServiceException("Full"));
        _viewModel.SelectedNote = note;

        // Act: Se intenta guardar.
        await _viewModel.SaveContentAsync([1]);

        // Assert: Se muestra el error y la nota no aparenta estar guardada.
        Assert.Equal("Full", _viewModel.ErrorMessage);
        Assert.Equal(originalUpdate, note.UpdateAt);
        _database.Verify(d => d.UpdateAsync(It.IsAny<Note>()), Times.Never);
    }

    [Fact]
    public async Task DictateAsyncWhenServiceFailsReturnsNullAndShowsError()
    {
        // Arrange: No hay micrófono.
        _speech.Setup(s => s.RecognizeAsync()).ThrowsAsync(new ServiceException("No microphone"));

        // Act: Se intenta dictar.
        var text = await _viewModel.DictateAsync();

        // Assert: No hay texto y se muestra el motivo.
        Assert.Null(text);
        Assert.Equal("No microphone", _viewModel.ErrorMessage);
    }

    private void SetupNotebooks(params string[] ids)
    {
        _database.Setup(d => d.ReadOwnAsync<Notebook>())
            .ReturnsAsync(ids.Select(id => new Notebook { Id = id, UserId = "u1", Name = id }).ToList());
    }

    private void SetupNotes(params Note[] notes)
    {
        _database.Setup(d => d.ReadOwnAsync<Note>()).ReturnsAsync(notes);
    }

    private static Note CreateNote(string id, string notebookId, bool hasContent = true)
    {
        return new Note
        {
            Id = id,
            UserId = "u1",
            NotebookId = notebookId,
            Title = $"Note {id}",
            CreatedAt = Now.DateTime.AddDays(-2),
            UpdateAt = Now.DateTime.AddDays(-1),
            FileLocation = hasContent ? $"https://storage/{id}.rtf" : null
        };
    }
}
