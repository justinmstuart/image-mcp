using System.Net;
using System.Net.Sockets;
using System.Text;

namespace image_mcp.Tests.Helpers;

/// <summary>
/// Minimal one-shot HTTP/1.1 server for tests.
/// </summary>
/// <remarks>
/// Accepts a single connection, captures the request headers, writes a canned response,
/// and then closes the connection. Supports optional pre-compressed bodies so tests can
/// exercise <see cref="System.Net.Http.HttpClient"/> automatic decompression without a
/// real network dependency.
/// </remarks>
internal sealed class OneShotHttpServer : IAsyncDisposable
{
    private static readonly byte[] HeaderTerminator = [(byte)'\r', (byte)'\n', (byte)'\r', (byte)'\n'];

    private readonly TcpListener _listener;
    private readonly Task _serveTask;
    private readonly byte[] _responseBytes;
    private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Initializes a new instance of the <see cref="OneShotHttpServer"/> class with an uncompressed text body.
    /// </summary>
    /// <param name="statusCode">The HTTP status code to return.</param>
    /// <param name="body">The response body text, or <c>null</c> for an empty body.</param>
    /// <param name="contentType">The <c>Content-Type</c> header value.</param>
    public OneShotHttpServer(HttpStatusCode statusCode, string? body, string contentType)
        : this(statusCode, body is null ? [] : Encoding.UTF8.GetBytes(body), contentType, contentEncoding: null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="OneShotHttpServer"/> class with a raw body.
    /// </summary>
    /// <param name="statusCode">The HTTP status code to return.</param>
    /// <param name="bodyBytes">The response body bytes, already encoded/compressed as required.</param>
    /// <param name="contentType">The <c>Content-Type</c> header value.</param>
    /// <param name="contentEncoding">The <c>Content-Encoding</c> header value, or <c>null</c> to omit it.</param>
    public OneShotHttpServer(HttpStatusCode statusCode, byte[] bodyBytes, string contentType, string? contentEncoding)
    {
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();

        BaseAddress = new Uri($"http://127.0.0.1:{((IPEndPoint)_listener.LocalEndpoint).Port}/");

        var header = $"HTTP/1.1 {(int)statusCode} {statusCode}\r\n" +
                     $"Content-Type: {contentType}\r\n" +
                     (contentEncoding is null ? string.Empty : $"Content-Encoding: {contentEncoding}\r\n") +
                     $"Content-Length: {bodyBytes.Length}\r\n" +
                     "Connection: close\r\n\r\n";

        _responseBytes = Encoding.ASCII.GetBytes(header).Concat(bodyBytes).ToArray();
        _serveTask = Task.Run(ServeOnceAsync);
    }

    /// <summary>
    /// Gets the base address the server is listening on.
    /// </summary>
    public Uri BaseAddress { get; }

    /// <summary>
    /// Gets the raw request headers received by the server. Empty until the request is handled.
    /// </summary>
    public string RequestHeaders { get; private set; } = string.Empty;

    /// <summary>
    /// Completes when the canned response has been written to the client.
    /// </summary>
    public Task Completed => _completed.Task;

    private async Task ServeOnceAsync()
    {
        try
        {
            using var client = await _listener.AcceptTcpClientAsync();
            using var stream = client.GetStream();

            RequestHeaders = await ReadRequestHeadersAsync(stream);

            await stream.WriteAsync(_responseBytes);
            await stream.FlushAsync();

            _completed.TrySetResult();
        }
        catch (Exception ex) when (ex is ObjectDisposedException or IOException or SocketException)
        {
            // Listener was stopped or the client disconnected during teardown.
            _completed.TrySetException(ex);
        }
    }

    private static async Task<string> ReadRequestHeadersAsync(NetworkStream stream)
    {
        using var request = new MemoryStream();
        var buffer = new byte[1024];

        while (true)
        {
            var read = await stream.ReadAsync(buffer);
            if (read <= 0)
            {
                break;
            }

            request.Write(buffer, 0, read);

            if (ContainsHeaderTerminator(request))
            {
                break;
            }
        }

        return Encoding.ASCII.GetString(request.ToArray());
    }

    private static bool ContainsHeaderTerminator(MemoryStream request)
    {
        var bytes = request.GetBuffer();
        var length = (int)request.Length;

        for (var i = 0; i <= length - HeaderTerminator.Length; i++)
        {
            var match = true;
            for (var j = 0; j < HeaderTerminator.Length; j++)
            {
                if (bytes[i + j] != HeaderTerminator[j])
                {
                    match = false;
                    break;
                }
            }

            if (match)
            {
                return true;
            }
        }

        return false;
    }

    public async ValueTask DisposeAsync()
    {
        _listener.Stop();
        try
        {
            await _serveTask;
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
