using System.Net;
using Microsoft.AspNetCore.Components.WebAssembly.Http;

namespace AssetManagement.Client.HttpHandlers;

public sealed class CookieCredentialsHandler
    : DelegatingHandler
{
    private readonly SemaphoreSlim _refreshLock =
        new(1, 1);

    private int _refreshVersion;

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        SetBrowserCredentials(request);

        // A request cannot normally be sent twice.
        // Therefore, prepare a copy before sending it.
        HttpRequestMessage retryRequest =
            await CloneRequestAsync(
                request,
                cancellationToken);

        int versionBeforeRequest =
            Volatile.Read(ref _refreshVersion);

        HttpResponseMessage response =
            await base.SendAsync(
                request,
                cancellationToken);

        if (response.StatusCode !=
                HttpStatusCode.Unauthorized ||
            IsAuthenticationRequest(request))
        {
            retryRequest.Dispose();
            return response;
        }

        await _refreshLock.WaitAsync(
            cancellationToken);

        try
        {
            bool anotherRequestAlreadyRefreshed =
                versionBeforeRequest !=
                Volatile.Read(ref _refreshVersion);

            if (!anotherRequestAlreadyRefreshed)
            {
                bool refreshSucceeded =
    await TryRefreshAsync(
        request.RequestUri,
        cancellationToken);

                if (!refreshSucceeded)
                {
                    retryRequest.Dispose();
                    return response;
                }

                Interlocked.Increment(
                    ref _refreshVersion);
            }

            response.Dispose();

            SetBrowserCredentials(retryRequest);

            return await base.SendAsync(
                retryRequest,
                cancellationToken);
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private async Task<bool> TryRefreshAsync(
    Uri? originalRequestUri,
    CancellationToken cancellationToken)
    {
        if (originalRequestUri is null ||
            !originalRequestUri.IsAbsoluteUri)
        {
            return false;
        }

        var refreshUri = new Uri(
            originalRequestUri,
            "/api/auth/refresh");

        using var refreshRequest =
            new HttpRequestMessage(
                HttpMethod.Post,
                refreshUri);

        SetBrowserCredentials(refreshRequest);

        using HttpResponseMessage refreshResponse =
            await base.SendAsync(
                refreshRequest,
                cancellationToken);

        return refreshResponse.IsSuccessStatusCode;
    }
    private static bool IsAuthenticationRequest(
        HttpRequestMessage request)
    {
        string path =
            request.RequestUri?.ToString() ??
            string.Empty;

        return path.Contains(
            "api/auth/login",
            StringComparison.OrdinalIgnoreCase)
            ||
            path.Contains(
                "api/auth/register",
                StringComparison.OrdinalIgnoreCase)
            ||
            path.Contains(
                "api/auth/refresh",
                StringComparison.OrdinalIgnoreCase)
            ||
            path.Contains(
                "api/auth/logout",
                StringComparison.OrdinalIgnoreCase);
    }

    private static void SetBrowserCredentials(
        HttpRequestMessage request)
    {
        request.SetBrowserRequestCredentials(
            BrowserRequestCredentials.Include);
    }

    private static async Task<HttpRequestMessage>
        CloneRequestAsync(
            HttpRequestMessage original,
            CancellationToken cancellationToken)
    {
        var clone = new HttpRequestMessage(
            original.Method,
            original.RequestUri)
        {
            Version = original.Version,
            VersionPolicy = original.VersionPolicy
        };

        foreach (var header in original.Headers)
        {
            clone.Headers.TryAddWithoutValidation(
                header.Key,
                header.Value);
        }

        if (original.Content is not null)
        {
            byte[] contentBytes =
                await original.Content
                    .ReadAsByteArrayAsync(
                        cancellationToken);

            clone.Content =
                new ByteArrayContent(contentBytes);

            foreach (var header in
                     original.Content.Headers)
            {
                clone.Content.Headers
                    .TryAddWithoutValidation(
                        header.Key,
                        header.Value);
            }
        }

        return clone;
    }
}