using Microsoft.Extensions.Configuration;

namespace EvernoteClone.Configuration;

public class AppSettings
{
    public FirebaseOptions Firebase { get; init; } = new();
    public AzureStorageOptions AzureStorage { get; init; } = new();
    public AzureSpeechOptions AzureSpeech { get; init; } = new();

    /// <summary>
    /// Lee la configuración de user-secrets y de las variables de entorno con prefijo EVERNOTECLONE_, que tienen prioridad.
    /// </summary>
    public static AppSettings Load()
    {
        return new ConfigurationBuilder()
            .AddUserSecrets<AppSettings>(optional: true)
            .AddEnvironmentVariables("EVERNOTECLONE_")
            .Build()
            .Get<AppSettings>() ?? new AppSettings();
    }
}
