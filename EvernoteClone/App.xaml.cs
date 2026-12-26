using System;
using System.Net.Http;
using System.Windows;
using EvernoteClone.Configuration;
using EvernoteClone.Services.Azure;
using EvernoteClone.Services.Firebase;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.Views;
using EvernoteClone.ViewModels;

namespace EvernoteClone;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    private readonly HttpClient _httpClient = new() { Timeout = TimeSpan.FromSeconds(30) };

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Evita que la aplicación termine al cerrar la ventana de login, antes de abrir la principal.
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        var settings = AppSettings.Load();
        if (!IsFirebaseConfigured(settings.Firebase))
        {
            ShowConfigurationError();
            Shutdown(1);
            return;
        }

        var authentication = new FirebaseAuthenticationService(_httpClient, settings.Firebase, TimeProvider.System);
        if (!TryLogin(authentication))
        {
            Shutdown();
            return;
        }

        var viewModel = CreateNotesViewModel(settings, authentication);
        ShowNotesWindow(viewModel);
        await viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _httpClient.Dispose();
        base.OnExit(e);
    }

    private static bool IsFirebaseConfigured(FirebaseOptions options)
    {
        // Solo se admite HTTPS porque el token viaja en cada petición a la base de datos.
        return !string.IsNullOrWhiteSpace(options.ApiKey)
               && Uri.TryCreate(options.DatabaseUrl, UriKind.Absolute, out var databaseUrl)
               && databaseUrl.Scheme == Uri.UriSchemeHttps;
    }

    private static void ShowConfigurationError()
    {
        MessageBox.Show("Firebase:ApiKey and Firebase:DatabaseUrl must be configured. See the README.", "EvernoteClone", MessageBoxButton.OK, MessageBoxImage.Error);
    }

    private static bool TryLogin(IAuthenticationService authentication)
    {
        return new LoginWindow(new LoginVm(authentication)).ShowDialog() == true;
    }

    private NotesVm CreateNotesViewModel(AppSettings settings, IAuthenticationService authentication)
    {
        return new NotesVm(
            authentication,
            new FirebaseDatabaseService(_httpClient, settings.Firebase, authentication),
            new AzureNoteContentStorage(settings.AzureStorage),
            new AzureSpeechService(settings.AzureSpeech),
            TimeProvider.System);
    }

    private void ShowNotesWindow(NotesVm viewModel)
    {
        MainWindow = new NotesWindow(viewModel);
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
    }
}
