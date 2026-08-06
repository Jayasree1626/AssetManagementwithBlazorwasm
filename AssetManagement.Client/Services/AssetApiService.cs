using AssetManagement.Contracts.Assets;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using System.Net;
using System.Net.Http.Json;
using AssetManagement.Contracts.Common;


namespace AssetManagement.Client.Services;

public sealed class AssetApiService : IAssetApiService
{
    private readonly HttpClient _httpClient;

    public AssetApiService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<AssetResponse>>
    GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        PagedResult<AssetResponse> result =
            await GetPagedAsync(
                new AssetQueryRequest
                {
                    PageNumber = 1,
                    PageSize = 100
                },
                cancellationToken);

        return result.Items;
    }

    public async Task<PagedResult<AssetResponse>>
    GetPagedAsync(
        AssetQueryRequest query,
        CancellationToken cancellationToken = default)
    {
        var queryParameters = new List<string>
    {
        $"pageNumber={query.PageNumber}",
        $"pageSize={query.PageSize}",
        $"sortBy={Uri.EscapeDataString(query.SortBy)}",
        $"sortDirection={Uri.EscapeDataString(query.SortDirection)}"
    };

        if (!string.IsNullOrWhiteSpace(
                query.SearchTerm))
        {
            queryParameters.Add(
                $"searchTerm={Uri.EscapeDataString(query.SearchTerm.Trim())}");
        }

        if (query.CategoryId.HasValue)
        {
            queryParameters.Add(
                $"categoryId={query.CategoryId.Value}");
        }

        if (query.StatusId.HasValue)
        {
            queryParameters.Add(
                $"statusId={query.StatusId.Value}");
        }

        if (!string.IsNullOrWhiteSpace(
                query.Location))
        {
            queryParameters.Add(
                $"location={Uri.EscapeDataString(query.Location.Trim())}");
        }

        string requestUri =
            "api/assets?" +
            string.Join("&", queryParameters);

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                requestUri);

        request.SetBrowserRequestCredentials(
            BrowserRequestCredentials.Include);

        using HttpResponseMessage response =
            await _httpClient.SendAsync(
                request,
                cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            string errorContent =
                await response.Content
                    .ReadAsStringAsync(
                        cancellationToken);

            throw new InvalidOperationException(
                errorContent);
        }

        PagedResult<AssetResponse>? result =
            await response.Content
                .ReadFromJsonAsync<
                    PagedResult<AssetResponse>>(
                        cancellationToken:
                            cancellationToken);

        return result
            ?? throw new InvalidOperationException(
                "The API returned an empty paged response.");
    }

    public async Task<AssetResponse> CreateAsync(
        CreateAssetRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync(
            "api/assets",
            request,
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            throw new InvalidOperationException(errorContent);
        }

        var createdAsset =
            await response.Content.ReadFromJsonAsync<AssetResponse>(
                cancellationToken: cancellationToken);

        return createdAsset
            ?? throw new InvalidOperationException(
                "The API returned an empty response.");
    }



    public async Task<AssetResponse?> GetByIdAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetAsync(
            $"api/assets/{id}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            throw new InvalidOperationException(errorContent);
        }

        return await response.Content
            .ReadFromJsonAsync<AssetResponse>(
                cancellationToken: cancellationToken);
    }



    public async Task<AssetResponse?> UpdateAsync(
    int id,
    UpdateAssetRequest request,
    CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PutAsJsonAsync(
            $"api/assets/{id}",
            request,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            throw new InvalidOperationException(errorContent);
        }

        return await response.Content
            .ReadFromJsonAsync<AssetResponse>(
                cancellationToken: cancellationToken);
    }



    public async Task<bool> DeleteAsync(
    int id,
    CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync(
            $"api/assets/{id}",
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorContent =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            throw new InvalidOperationException(errorContent);
        }

        return true;
    }
}
