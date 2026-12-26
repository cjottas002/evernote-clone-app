using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using EvernoteClone.Configuration;
using EvernoteClone.Models;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Firebase;
using EvernoteClone.Tests._Shared;
using Xunit;

namespace EvernoteClone.Tests.Services.Firebase;

public class FirebaseAuthenticationServiceTests
{
    private const string LoginResponse =
        """{"localId":"u1","idToken":"token1","refreshToken":"refresh1","expiresIn":"3600"}""";

    private static readonly User User = new() { UserName = "jose@example.com", Password = "secret" };

    private readonly FakeHttpMessageHandler _http = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 1, 2, 10, 0, 0, TimeSpan.Zero));
    private readonly FirebaseAuthenticationService _service;

    public FirebaseAuthenticationServiceTests()
    {
        _service = new FirebaseAuthenticationService(new HttpClient(_http), new FirebaseOptions { ApiKey = "KEY" }, _time);
    }

    [Theory]
    [InlineData(false, "https://identitytoolkit.googleapis.com/v1/accounts:signInWithPassword?key=KEY")]
    [InlineData(true, "https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=KEY")]
    public async Task AuthenticationCallsItsEndpointAndOpensSession(bool isRegistering, string expectedUrl)
    {
        // Arrange: Firebase acepta las credenciales.
        _http.Returns(LoginResponse);

        // Act: Se inicia sesión o se registra la cuenta.
        await (isRegistering ? _service.RegisterAsync(User) : _service.LoginAsync(User));

        // Assert: Se usa la dirección correcta, con la clave, y queda abierta la sesión.
        Assert.Equal(expectedUrl, Assert.Single(_http.Requests).Url);
        Assert.Equal("u1", _service.UserId);
        Assert.Equal("token1", await _service.GetIdTokenAsync());
    }

    [Theory]
    [InlineData("INVALID_LOGIN_CREDENTIALS", "The user name or password is incorrect.")]
    [InlineData("WEAK_PASSWORD : Password should be at least 6 characters", "The password must have at least 6 characters.")]
    [InlineData("SOMETHING_NEW", "The server rejected the request: SOMETHING_NEW")]
    public async Task LoginAsyncWhenRejectedExplainsReason(string code, string expectedMessage)
    {
        // Arrange: Firebase rechaza la petición con su formato de error.
        _http.Returns($$$"""{"error":{"code":400,"message":"{{{code}}}"}}""", HttpStatusCode.BadRequest);

        // Act: Se intenta iniciar sesión.
        var exception = await Assert.ThrowsAsync<ServiceException>(() => _service.LoginAsync(User));

        // Assert: El mensaje se puede mostrar al usuario.
        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public async Task LoginAsyncWithoutConnectionThrowsServiceException()
    {
        // Arrange: No hay conexión.
        _http.Throws(new HttpRequestException());

        // Act: Se intenta iniciar sesión.
        var exception = await Assert.ThrowsAsync<ServiceException>(() => _service.LoginAsync(User));

        // Assert: Se conserva la causa original.
        Assert.IsType<HttpRequestException>(exception.InnerException);
    }

    [Theory]
    [InlineData(54, "token1", 1)]
    [InlineData(55, "token2", 2)]
    public async Task GetIdTokenAsyncRefreshesTokenBeforeItExpires(int elapsedMinutes, string expectedToken, int expectedRequests)
    {
        // Arrange: El token dura 60 minutos y se renueva cuando quedan 5.
        _http.Returns(LoginResponse)
            .Returns("""{"user_id":"u1","id_token":"token2","refresh_token":"refresh2","expires_in":"3600"}""");
        await _service.LoginAsync(User);
        _time.Now += TimeSpan.FromMinutes(elapsedMinutes);

        // Act: Se pide el token.
        var token = await _service.GetIdTokenAsync();

        // Assert: Solo se renueva dentro del margen.
        Assert.Equal(expectedToken, token);
        Assert.Equal(expectedRequests, _http.Requests.Count);
        if (expectedRequests == 2)
        {
            Assert.Equal("https://securetoken.googleapis.com/v1/token?key=KEY", _http.Requests[1].Url);
            Assert.Equal("grant_type=refresh_token&refresh_token=refresh1", _http.Requests[1].Body);
        }
    }
}
