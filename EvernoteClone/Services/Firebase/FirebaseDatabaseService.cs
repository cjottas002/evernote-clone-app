using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using EvernoteClone.Configuration;
using EvernoteClone.Models;
using EvernoteClone.Models.Interfaces;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EvernoteClone.Services.Firebase;

public class FirebaseDatabaseService(HttpClient httpClient, FirebaseOptions options, IAuthenticationService authentication)
    : IDatabaseService
{
    public async Task<IReadOnlyList<T>> ReadOwnAsync<T>() where T : IHasId
    {
        var result = await SendAsync(HttpMethod.Get, GetCollection<T>(), CreateOwnerFilter());

        return ReadItems<T>(result);
    }

    public async Task InsertAsync<T>(T item) where T : IHasId
    {
        var result = await SendAsync(HttpMethod.Post, GetCollection<T>(), body: item);

        item.Id = GetGeneratedId(result);
    }

    public Task UpdateAsync<T>(T item) where T : IHasId
    {
        if (string.IsNullOrEmpty(item.Id))
            throw new ArgumentException("The item has not been inserted yet.", nameof(item));

        return SendAsync(HttpMethod.Patch, $"{GetCollection<T>()}/{Uri.EscapeDataString(item.Id)}", body: item);
    }

    private static string GetCollection<T>()
    {
        return typeof(T).Name.ToLowerInvariant();
    }

    private string CreateOwnerFilter()
    {
        // El filtro se aplica en el servidor: las reglas de la base solo permiten leer los elementos propios.
        var owner = Uri.EscapeDataString(JsonConvert.ToString(authentication.UserId));

        return $"&orderBy=%22UserId%22&equalTo={owner}";
    }

    private async Task<JToken> SendAsync(HttpMethod method, string resource, string query = "", object? body = null)
    {
        var token = Uri.EscapeDataString(await authentication.GetIdTokenAsync());
        using var request = CreateRequest(method, $"{resource}.json?auth={token}{query}", body);

        return await httpClient.SendToFirebaseAsync(request);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string resource, object? body)
    {
        var request = new HttpRequestMessage(method, $"{options.DatabaseUrl.TrimEnd('/')}/{resource}");
        if (body is null) return request;

        request.Content = new StringContent(JsonConvert.SerializeObject(body), Encoding.UTF8, "application/json");
        return request;
    }

    private static List<T> ReadItems<T>(JToken result) where T : IHasId
    {
        // Firebase devuelve null cuando no hay ningún elemento.
        if (result is not JObject entries) return [];

        var items = new List<T>();
        foreach (var (id, value) in entries)
        {
            if (value is null || value.ToObject<T>() is not { } item) continue;

            item.Id = id;
            items.Add(item);
        }

        return items;
    }

    private static string GetGeneratedId(JToken result)
    {
        return (string?)(result as JObject)?["name"]
               ?? throw new ServiceException("The server returned an unexpected response.");
    }
}
