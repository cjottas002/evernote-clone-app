using System.Net.Http;
using System.Threading.Tasks;
using EvernoteClone.Services.Exceptions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EvernoteClone.Services.Firebase;

internal static class FirebaseHttpClientExtensions
{
    /// <summary>Envía la petición y traduce los fallos de red y de Firebase a <see cref="ServiceException"/>.</summary>
    public static async Task<JToken> SendToFirebaseAsync(this HttpClient httpClient, HttpRequestMessage request)
    {
        try
        {
            using var response = await httpClient.SendAsync(request);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new ServiceException(GetErrorMessage(body));

            return JToken.Parse(body);
        }
        catch (JsonException exception)
        {
            throw new ServiceException("The server returned an unexpected response.", exception);
        }
        catch (HttpRequestException exception)
        {
            throw new ServiceException("Could not reach the server. Check your connection.", exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new ServiceException("The server took too long to respond.", exception);
        }
    }

    private static string GetErrorMessage(string body)
    {
        var code = GetErrorCode(body);

        // Algunos códigos llevan un detalle detrás: 'WEAK_PASSWORD : Password should be at least 6 characters'.
        return code.Split(' ')[0] switch
        {
            "INVALID_LOGIN_CREDENTIALS" or "EMAIL_NOT_FOUND" or "INVALID_PASSWORD" => "The user name or password is incorrect.",
            "INVALID_EMAIL" => "The user name must be a valid email address.",
            "EMAIL_EXISTS" => "There is already an account with that email address.",
            "WEAK_PASSWORD" => "The password must have at least 6 characters.",
            "USER_DISABLED" => "This account is disabled.",
            "TOO_MANY_ATTEMPTS_TRY_LATER" => "Too many attempts. Try again later.",
            "TOKEN_EXPIRED" or "INVALID_REFRESH_TOKEN" or "USER_NOT_FOUND" => "Your session has expired. Restart the application and log in again.",
            "" => "The server rejected the request.",
            _ => $"The server rejected the request: {code}"
        };
    }

    private static string GetErrorCode(string body)
    {
        try
        {
            // Authentication devuelve un objeto en 'error' y Realtime Database, un texto.
            var error = (JToken.Parse(body) as JObject)?["error"];
            var message = error is JObject details ? details["message"] : error;
            return message?.ToString() ?? string.Empty;
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }
}
