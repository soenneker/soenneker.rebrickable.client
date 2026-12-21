using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Soenneker.Dtos.HttpClientOptions;
using Soenneker.Extensions.Configuration;
using Soenneker.Rebrickable.Client.Abstract;
using Soenneker.Utils.HttpClientCache.Abstract;

namespace Soenneker.Rebrickable.Client;

/// <inheritdoc cref="IRebrickableHttpClient" />
public sealed class RebrickableHttpClient : IRebrickableHttpClient
{
    private readonly IHttpClientCache _httpClientCache;
    private readonly IConfiguration _config;
    private static readonly string _prefix = nameof(RebrickableHttpClient) + ":" + System.Security.Cryptography.RandomNumberGenerator.GetHexString(16, lowercase: true);
    private static long _nextId;
    private readonly string _cacheKey = string.Create(_prefix.Length + 16, Interlocked.Increment(ref _nextId), static (buffer, id) =>
    {
        _prefix.AsSpan().CopyTo(buffer);
        id.TryFormat(buffer[_prefix.Length..], out _, "x16");
    });

    private static readonly Uri _prodBaseAddress = new("https://rebrickable.com/");

    public RebrickableHttpClient(IHttpClientCache httpClientCache, IConfiguration config)
    {
        _httpClientCache = httpClientCache;
        _config = config;
    }

    public ValueTask<HttpClient> Get(CancellationToken cancellationToken = default)
    {
        return _httpClientCache.Get(_cacheKey, _config, static config =>
        {
            var apiKey = config.GetStringStrict("Rebrickable:ApiKey");

            return new HttpClientOptions
            {
                BaseAddress = config["Rebrickable:ClientBaseUrl"] is { } url ? new Uri(url) : _prodBaseAddress,
                DefaultRequestHeaders = new Dictionary<string, string>
                {
                    {"Authorization", "key " + apiKey},
                }
            };
        }, cancellationToken);
    }

    public void Dispose()
    {
        _httpClientCache.RemoveSync(_cacheKey);
    }

    public ValueTask DisposeAsync()
    {
        return _httpClientCache.Remove(_cacheKey);
    }
}
