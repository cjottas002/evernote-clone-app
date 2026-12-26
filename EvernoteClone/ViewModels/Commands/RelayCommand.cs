using System;
using System.Windows.Input;

namespace EvernoteClone.ViewModels.Commands;

public class RelayCommand(Action execute) : ICommand
{
    // El comando siempre está disponible, así que no hay cambios que notificar.
    public event EventHandler? CanExecuteChanged
    {
        add { }
        remove { }
    }

    public bool CanExecute(object? parameter)
    {
        return true;
    }

    public void Execute(object? parameter)
    {
        execute();
    }
}
