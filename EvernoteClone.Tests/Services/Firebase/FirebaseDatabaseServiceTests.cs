using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using EvernoteClone.Configuration;
using EvernoteClone.Models;
using EvernoteClone.Services.Exceptions;
using EvernoteClone.Services.Firebase;
using EvernoteClone.Services.Interfaces;
using EvernoteClone.Tests._Shared;
using Moq;
using Newtonsoft.Json.Linq;
using Xunit;

namespace EvernoteClone.Tests.Services.Firebase;

public class FirebaseDatabaseServiceTests
{
    private readonly FakeHttpMessageHandler _http = new();
    private readonly FirebaseDatabaseService _service;

    public FirebaseDatabaseServiceTests()
    {
        var authentication = new Mock<IAuthenticationService>();
        authentication.Setup(a => a.UserId).Returns("u1");
        authentication.Setup(a => a.GetIdTokenAsync()).ReturnsAsync("token1");

        _service = new FirebaseDatabaseService(new HttpClient(_http),
            new FirebaseOptions { DatabaseUrl = "https://db.example.com/" }, authentication.Object);
    }

    [Fact]
    public async Task ReadOwnAsyncRequestsOnlyOwnItems()
    {
        // Arrange: La base devuelve un cuaderno identificado por su clave.
        _http.Returns("""{"n1":{"Id":null,"UserId":"u1","Name":"Work"}}""");

        // Act: Se leen los cuadernos.
        var notebooks = await _service.ReadOwnAsync<Notebook>();

        // Assert: La petición va autenticada y filtrada por usuario, y el cuaderno recibe su identificador.
        Assert.Equal("https://db.example.com/notebook.json?auth=token1&orderBy=%22UserId%22&equalTo=%22u1%22",
            Assert.Single(_http.Requests).Url);
        var notebook = Assert.Single(notebooks);
        Assert.Equal(("n1", "Work"), (notebook.Id, notebook.Name));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{}")]
    public async Task ReadOwnAsyncWithoutItemsReturnsEmptyList(string body)
    {
        // Arrange: El usuario todavía no tiene cuadernos.
        _http.Returns(body);

        // Act: Se leen los cuadernos.
        var notebooks = await _service.ReadOwnAsync<Notebook>();

        // Assert: La lista está vacía y no se produce ningún error.
        Assert.Empty(notebooks);
    }

    [Fact]
    public async Task ReadOwnAsyncWhenDeniedThrowsServiceException()
    {
        // Arrange: Las reglas rechazan la lectura. Aquí el error es un texto, no un objeto.
        _http.Returns("""{"error":"Permission denied"}""", HttpStatusCode.Unauthorized);

        // Act: Se intentan leer los cuadernos.
        var exception = await Assert.ThrowsAsync<ServiceException>(() => _service.ReadOwnAsync<Notebook>());

        // Assert: Se informa del motivo.
        Assert.Equal("The server rejected the request: Permission denied", exception.Message);
    }

    [Fact]
    public async Task InsertAsyncAssignsGeneratedId()
    {
        // Arrange: Firebase devuelve la clave que ha generado.
        _http.Returns("""{"name":"n9"}""");
        var notebook = new Notebook { UserId = "u1", Name = "Work" };

        // Act: Se guarda el cuaderno.
        await _service.InsertAsync(notebook);

        // Assert: Se envía a su colección y recibe el identificador.
        var request = Assert.Single(_http.Requests);
        Assert.Equal((HttpMethod.Post, "https://db.example.com/notebook.json?auth=token1"), (request.Method, request.Url));
        Assert.Equal("Work", (string?)JObject.Parse(request.Body)["Name"]);
        Assert.Equal("n9", notebook.Id);
    }

    [Fact]
    public async Task UpdateAsyncPatchesItem()
    {
        // Arrange: Se cambia una nota existente.
        _http.Returns("{}");

        // Act: Se actualiza.
        await _service.UpdateAsync(new Note { Id = "a", UserId = "u1" });

        // Assert: Se modifica solo esa nota.
        var request = Assert.Single(_http.Requests);
        Assert.Equal((HttpMethod.Patch, "https://db.example.com/note/a.json?auth=token1"), (request.Method, request.Url));
    }

    [Fact]
    public async Task UpdateAsyncWithoutIdSendsNothing()
    {
        // Arrange: La nota no se ha insertado. Sin identificador, la petición afectaría a toda la colección.

        // Act: Se intenta actualizar.
        await Assert.ThrowsAsync<ArgumentException>(() => _service.UpdateAsync(new Note()));

        // Assert: No se envía ninguna petición.
        Assert.Empty(_http.Requests);
    }
}
