using System;
using System.Threading.Tasks;
using Azure;
using Azure.Storage.Blobs;
using EvernoteClone.Configuration;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;

namespace EvernoteClone.Services.Azure;

public class AzureNoteContentStorage(AzureStorageOptions options) : INoteContentStorage
{
    public Task<string> SaveAsync(string noteId, byte[] content)
    {
        return ExecuteAsync("The note could not be saved to Azure Storage.",
            container => UploadAsync(container, noteId, content));
    }

    public Task<byte[]> LoadAsync(string noteId)
    {
        return ExecuteAsync("The note could not be loaded from Azure Storage.",
            container => DownloadAsync(container, noteId));
    }

    private async Task<T> ExecuteAsync<T>(string errorMessage, Func<BlobContainerClient, Task<T>> operation)
    {
        if (string.IsNullOrWhiteSpace(options.ConnectionString))
            throw new ServiceException("AzureStorage:ConnectionString is not configured.");

        try
        {
            return await operation(new BlobContainerClient(options.ConnectionString, options.ContainerName));
        }
        catch (Exception exception) when (exception is RequestFailedException or AggregateException or FormatException)
        {
            throw new ServiceException(errorMessage, exception);
        }
    }

    private static async Task<string> UploadAsync(BlobContainerClient container, string noteId, byte[] content)
    {
        await container.CreateIfNotExistsAsync();

        var blob = GetBlob(container, noteId);
        await blob.UploadAsync(BinaryData.FromBytes(content), overwrite: true);

        return blob.Uri.ToString();
    }

    private static BlobClient GetBlob(BlobContainerClient container, string noteId)
    {
        return container.GetBlobClient($"{noteId}.rtf");
    }

    private static async Task<byte[]> DownloadAsync(BlobContainerClient container, string noteId)
    {
        var result = await GetBlob(container, noteId).DownloadContentAsync();

        return result.Value.Content.ToArray();
    }
}
