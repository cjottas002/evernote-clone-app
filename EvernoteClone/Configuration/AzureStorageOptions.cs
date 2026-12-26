namespace EvernoteClone.Configuration;

public class AzureStorageOptions
{
    public string ConnectionString { get; init; } = string.Empty;
    public string ContainerName { get; init; } = "notes";
}
