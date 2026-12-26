using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using EvernoteClone.Configuration;
using EvernoteClone.Models;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Interfaces;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace EvernoteClone.Services.Firebase;

public class FirebaseAuthenticationService(HttpClient httpClient, FirebaseOptions options, TimeProvider timeProvider)
    : IAuthenticationService
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromMinutes(5);

    private UserSession? _session;

    public string UserId => Session.UserId;

    private UserSession Session => _session ?? throw new InvalidOperationException("No user has logged in.");

    public Task LoginAsync(User user)
    {
        return AuthenticateAsync("signInWithPassword", user);
    }

    public Task RegisterAsync(User user)
    {
        return AuthenticateAsync("signUp", user);
    }

    public async Task<string> GetIdTokenAsync()
    {
        if (IsSessionAboutToExpire())
            await RefreshSessionAsync();

        return Session.IdToken;
    }

    private async Task AuthenticateAsync(string operation, User user)
    {
        using var request = CreateAuthenticationRequest(operation, user);
        var result = await httpClient.SendToFirebaseAsync(request);

        _session = CreateSession(result, "localId", "idToken", "refreshToken", "expiresIn");
    }

    private HttpRequestMessage CreateAuthenticationRequest(string operation, User user)
    {
        var body = JsonConvert.SerializeObject(new
        {
            email = user.UserName,
            password = user.Password,
            returnSecureToken = true
        });

        return new HttpRequestMessage(HttpMethod.Post,
            $"https://identitytoolkit.googleapis.com/v1/accounts:{operation}?key={Uri.EscapeDataString(options.ApiKey)}")
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };
    }

    private UserSession CreateSession(JToken result, string userId, string idToken, string refreshToken, string expiresIn)
    {
        var lifetime = TimeSpan.FromSeconds(double.Parse(GetRequired(result, expiresIn), CultureInfo.InvariantCulture));

        return new UserSession(
            GetRequired(result, userId),
            GetRequired(result, idToken),
            GetRequired(result, refreshToken),
            timeProvider.GetUtcNow() + lifetime);
    }

    private static string GetRequired(JToken result, string name)
    {
        return (string?)(result as JObject)?[name]
               ?? throw new ServiceException("The server returned an unexpected response.");
    }

    private bool IsSessionAboutToExpire()
    {
        return Session.ExpiresAt - timeProvider.GetUtcNow() <= RefreshMargin;
    }

    private async Task RefreshSessionAsync()
    {
        using var request = CreateRefreshRequest();
        var result = await httpClient.SendToFirebaseAsync(request);

        _session = CreateSession(result, "user_id", "id_token", "refresh_token", "expires_in");
    }

    private HttpRequestMessage CreateRefreshRequest()
    {
        return new HttpRequestMessage(HttpMethod.Post,
            $"https://securetoken.googleapis.com/v1/token?key={Uri.EscapeDataString(options.ApiKey)}")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "refresh_token",
                ["refresh_token"] = Session.RefreshToken
            })
        };
    }
}
