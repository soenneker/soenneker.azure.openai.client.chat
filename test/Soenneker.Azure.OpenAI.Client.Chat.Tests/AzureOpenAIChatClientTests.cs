using OpenAI.Chat;
using Azure.AI.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using System;
using System.Threading;
using System.Threading.Tasks;
using Soenneker.Azure.OpenAI.Client.Chat.Abstract;
using Soenneker.Tests.HostedUnit;

namespace Soenneker.Azure.OpenAI.Client.Chat.Tests;

[ClassDataSource<Host>(Shared = SharedType.PerTestSession)]
public class AzureOpenAIChatClientTests : HostedUnitTest
{
    private readonly IAzureOpenAIChatClient _util;

    public AzureOpenAIChatClientTests(Host host) : base(host)
    {
        _util = Resolve<IAzureOpenAIChatClient>(true);
    }

    [Test]
    public async Task Caches_client_and_rejects_late_options(CancellationToken cancellationToken)
    {
        IConfigurationRoot config = new ConfigurationBuilder().AddInMemoryCollection().Build();
        config["Azure:OpenAI:Uri"] = "https://example.invalid/";
        config["Azure:OpenAI:ApiKey"] = "offline-test";
        using var parent = new AzureOpenAIClientUtil(NullLogger<AzureOpenAIClient>.Instance, config);
        using var provider = new AzureOpenAIChatClient(NullLogger<ChatClient>.Instance, config, parent);
        provider.SetOptions("test-deployment");
        var first = await provider.Get(cancellationToken);
        var second = await provider.Get(cancellationToken);
        if (!ReferenceEquals(first, second) || first is null)
            throw new InvalidOperationException("Expected one cached client.");

        try
        {
            provider.SetOptions("test-deployment");
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("Options were accepted after client creation.");
    }
}
