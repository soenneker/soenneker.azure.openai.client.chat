using System;
using System.Threading;
using System.Threading.Tasks;
using Azure.AI.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using Soenneker.Azure.OpenAI.Client.Abstract;
using Soenneker.Azure.OpenAI.Client.Chat.Abstract;
using Soenneker.Extensions.String;
using Soenneker.Extensions.ValueTask;
using Soenneker.Utils.AsyncSingleton;

// ReSharper disable InconsistentNaming

namespace Soenneker.Azure.OpenAI.Client.Chat;

public sealed class AzureOpenAIChatClient : IAzureOpenAIChatClient
{
    // This private wrapper also serializes option changes with client creation.
    private readonly AsyncSingleton<ChatClient> _client;
    private readonly ILogger<ChatClient> _logger;
    private readonly IConfiguration _configuration;
    private readonly IAzureOpenAIClientUtil _azureOpenAiClientUtil;

    private string? _deployment;
    private bool _clientCreated;

    public AzureOpenAIChatClient(ILogger<ChatClient> logger, IConfiguration configuration, IAzureOpenAIClientUtil azureOpenAiClientUtil)
    {
        _logger = logger;
        _configuration = configuration;
        _azureOpenAiClientUtil = azureOpenAiClientUtil;
        _client = new AsyncSingleton<ChatClient>(this,
            static (state, token) => ((AzureOpenAIChatClient)state).CreateClient(token));
    }

    private async ValueTask<ChatClient> CreateClient(CancellationToken ct)
    {
        AzureOpenAIClient azureClient = await _azureOpenAiClientUtil.Get(ct).NoSync();

        string? deployment = Volatile.Read(ref _deployment) ?? _configuration["Azure:OpenAI:Chat:Deployment"];

        lock (_client)
        {
            if (!_deployment.IsNullOrEmpty())
                deployment = _deployment;

            deployment.ThrowIfNullOrWhiteSpace();

            if (_logger.IsEnabled(LogLevel.Debug))
                _logger.LogDebug("Creating Azure OpenAI Chat client with deployment ({deployment})...", deployment);

            ChatClient client = azureClient.GetChatClient(deployment);
            _clientCreated = true;
            return client;
        }
    }

    public void SetOptions(string deployment)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(deployment);

        lock (_client)
        {
            if (_clientCreated)
                throw new InvalidOperationException("The deployment must be set before the Azure OpenAI chat client is created.");

            _deployment = deployment;
        }
    }

    public ValueTask<ChatClient> Get(CancellationToken cancellationToken = default)
    {
        return _client.Get(cancellationToken);
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    public ValueTask DisposeAsync()
    {
        return _client.DisposeAsync();
    }
}
