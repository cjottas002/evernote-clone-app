using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace EvernoteClone.Tests._Shared;

/// <summary>Devuelve respuestas preparadas, en orden, y guarda las peticiones recibidas.</summary>
internal class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpResponseMessage>> _responses = new();

    public List<(HttpMethod Method, string Url, string Body)> Requests { get; } = [];

    public FakeHttpMessageHandler Returns(string body, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        _responses.Enqueue(() => new HttpResponseMessage(statusCode) { Content = new StringContent(body) });
        return this;
    }

    public FakeHttpMessageHandler Throws(Exception exception)
    {
        _responses.Enqueue(() => throw exception);
        return this;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.Method, request.RequestUri!.AbsoluteUri, body));

        return _responses.Dequeue()();
    }
}
