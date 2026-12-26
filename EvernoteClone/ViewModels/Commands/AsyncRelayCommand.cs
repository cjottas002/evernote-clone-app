using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace EvernoteClone.ViewModels.Commands;

/// <summary>Comando asíncrono que no se puede volver a ejecutar hasta que termina.</summary>
public class AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    private bool _isExecuting;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return !_isExecuting && (canExecute?.Invoke() ?? true);
    }

    public async void Execute(object? parameter)
    {
        await ExecuteAsync();
    }

    public async Task ExecuteAsync()
    {
        if (!CanExecute(null)) return;

        SetExecuting(true);
        try
        {
            await execute();
        }
        finally
        {
            SetExecuting(false);
        }
    }

    public void NotifyCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SetExecuting(bool isExecuting)
    {
        _isExecuting = isExecuting;
        NotifyCanExecuteChanged();
    }
}
