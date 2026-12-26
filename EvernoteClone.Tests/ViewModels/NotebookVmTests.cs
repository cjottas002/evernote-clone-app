using System.Collections.Generic;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.ViewModels;
using Xunit;

namespace EvernoteClone.Tests.ViewModels;

public class NotebookVmTests
{
    private readonly List<Notebook> _saved = [];
    private bool _saveSucceeds = true;
    private readonly NotebookVm _viewModel;

    public NotebookVmTests()
    {
        var notebook = new Notebook { Id = "n1", UserId = "u1", Name = "Work" };
        _viewModel = new NotebookVm(notebook, renamed =>
        {
            _saved.Add(renamed);
            return Task.FromResult(_saveSucceeds);
        });
    }

    [Fact]
    public async Task EndEditingCommandSavesTrimmedName()
    {
        // Arrange: Se edita el nombre con espacios sobrantes.
        _viewModel.StartEditingCommand.Execute(null);
        _viewModel.Name = " Home ";

        // Act: Se termina la edición y llega la segunda llamada que provoca la pérdida del foco.
        await _viewModel.EndEditingCommand.ExecuteAsync();
        await _viewModel.EndEditingCommand.ExecuteAsync();

        // Assert: Se guarda una sola vez, con el nombre limpio y sin perder el propietario.
        var saved = Assert.Single(_saved);
        Assert.Equal(("n1", "u1", "Home"), (saved.Id, saved.UserId, saved.Name));
        Assert.Equal("Home", _viewModel.Name);
        Assert.False(_viewModel.IsEditing);
    }

    [Theory]
    [InlineData("  ")]
    [InlineData("Work")]
    public async Task EndEditingCommandWithoutNewNameKeepsOriginal(string name)
    {
        // Arrange: Se deja el nombre en blanco o igual que estaba.
        _viewModel.StartEditingCommand.Execute(null);
        _viewModel.Name = name;

        // Act: Se termina la edición.
        await _viewModel.EndEditingCommand.ExecuteAsync();

        // Assert: No se guarda nada y se conserva el nombre original.
        Assert.Empty(_saved);
        Assert.Equal("Work", _viewModel.Name);
    }

    [Fact]
    public async Task EndEditingCommandWhenSaveFailsRestoresName()
    {
        // Arrange: El guardado va a fallar.
        _saveSucceeds = false;
        _viewModel.StartEditingCommand.Execute(null);
        _viewModel.Name = "Home";

        // Act: Se termina la edición.
        await _viewModel.EndEditingCommand.ExecuteAsync();

        // Assert: La lista vuelve a mostrar el nombre que sigue guardado.
        Assert.Equal("Work", _viewModel.Name);
    }
}
