using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using EvernoteClone.Models;
using EvernoteClone.Models.Base;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.ViewModels.Commands;

namespace EvernoteClone.ViewModels;

public class LoginVm : ObservableObject
{
    private readonly IAuthenticationService _authentication;

    private string _userName = string.Empty;
    private string _name = string.Empty;
    private string _lastName = string.Empty;
    private string _password = string.Empty;
    private string _confirmPassword = string.Empty;
    private string? _errorMessage;
    private bool _isRegistering;

    public LoginVm(IAuthenticationService authentication)
    {
        _authentication = authentication;

        LoginCommand = new AsyncRelayCommand(LoginAsync, CanLogin);
        RegisterCommand = new AsyncRelayCommand(RegisterAsync, CanRegister);
        SwitchViewCommand = new RelayCommand(SwitchView);
    }

    public event EventHandler? Authenticated;

    public AsyncRelayCommand LoginCommand { get; }
    public AsyncRelayCommand RegisterCommand { get; }
    public RelayCommand SwitchViewCommand { get; }

    public string UserName
    {
        get => _userName;
        set => SetInput(ref _userName, value);
    }

    public string Name
    {
        get => _name;
        set => SetInput(ref _name, value);
    }

    public string LastName
    {
        get => _lastName;
        set => SetInput(ref _lastName, value);
    }

    public string Password
    {
        get => _password;
        set => SetInput(ref _password, value);
    }

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => SetInput(ref _confirmPassword, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set => SetProperty(ref _errorMessage, value);
    }

    public bool IsRegistering
    {
        get => _isRegistering;
        private set
        {
            if (!SetProperty(ref _isRegistering, value)) return;

            OnPropertyChanged(nameof(IsLoggingIn));
        }
    }

    public bool IsLoggingIn => !IsRegistering;

    private Task LoginAsync()
    {
        return AuthenticateAsync(_authentication.LoginAsync);
    }

    private async Task AuthenticateAsync(Func<User, Task> authenticate)
    {
        ErrorMessage = null;

        try
        {
            await authenticate(CreateUser());
        }
        catch (ServiceException exception)
        {
            ErrorMessage = exception.Message;
            return;
        }

        Authenticated?.Invoke(this, EventArgs.Empty);
    }

    private User CreateUser()
    {
        return new User
        {
            UserName = UserName.Trim(),
            Password = Password,
            Name = Name,
            LastName = LastName
        };
    }

    private bool CanLogin()
    {
        return !string.IsNullOrWhiteSpace(UserName) && !string.IsNullOrEmpty(Password);
    }

    private Task RegisterAsync()
    {
        return AuthenticateAsync(_authentication.RegisterAsync);
    }

    private bool CanRegister()
    {
        return CanLogin() && Password == ConfirmPassword;
    }

    private void SwitchView()
    {
        IsRegistering = !IsRegistering;
        ErrorMessage = null;
    }

    private void SetInput(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (!SetProperty(ref field, value, propertyName)) return;

        LoginCommand.NotifyCanExecuteChanged();
        RegisterCommand.NotifyCanExecuteChanged();
    }
}
