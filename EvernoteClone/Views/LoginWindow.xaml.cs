using System;
using System.Windows;
using EvernoteClone.ViewModels;

namespace EvernoteClone.Views;

/// <summary>
/// Interaction logic for LoginWindow.xaml
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginVm _viewModel;

    public LoginWindow(LoginVm viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        _viewModel.Authenticated += ViewModel_Authenticated;
        DataContext = viewModel;
    }

    private void ViewModel_Authenticated(object? sender, EventArgs e)
    {
        // La respuesta puede llegar después de que el usuario haya cerrado la ventana.
        if (IsVisible)
            DialogResult = true;
    }

    // PasswordBox no permite enlazar la contraseña.
    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.Password = PasswordBox.Password;
    }

    private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        _viewModel.ConfirmPassword = ConfirmPasswordBox.Password;
    }
}
