using System;
using System.Threading.Tasks;
using EvernoteClone.ViewModels.Commands;
using Xunit;

namespace EvernoteClone.Tests.ViewModels.Commands;

public class AsyncRelayCommandTests
{
    [Fact]
    public async Task ExecuteAsyncWhileRunningIgnoresSecondCall()
    {
        // Arrange: La operación queda pendiente hasta que la prueba la completa.
        var pending = new TaskCompletionSource();
        var executions = 0;
        var command = new AsyncRelayCommand(() =>
        {
            executions++;
            return pending.Task;
        });

        // Act: Se lanza dos veces antes de que termine la primera.
        var first = command.ExecuteAsync();
        await command.ExecuteAsync();
        var canExecuteWhileRunning = command.CanExecute(null);
        pending.SetResult();
        await first;

        // Assert: Solo se ejecuta una vez y el comando vuelve a estar disponible.
        Assert.Equal(1, executions);
        Assert.False(canExecuteWhileRunning);
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task ExecuteAsyncWhenOperationFailsBecomesAvailableAgain()
    {
        // Arrange: La operación siempre falla.
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException());

        // Act: Se ejecuta el comando.
        await Assert.ThrowsAsync<InvalidOperationException>(command.ExecuteAsync);

        // Assert: El fallo no deja el comando bloqueado.
        Assert.True(command.CanExecute(null));
    }
}
