using Anthropic.SDK;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;

namespace DiscordModAutomaton;

class Program
{
    static async Task Main(string[] args)
    {
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);
        IServiceCollection services = builder.Services;
        
        // Setup Anthropic
        services.AddSingleton((_) => new AnthropicClient(builder.Configuration.GetValue<string>("Anthropic:ApiKey")));

        // Setup Discord Gateway
        services.AddDiscordGateway(options =>
        {
            options.Intents = GatewayIntents.GuildMessages | GatewayIntents.DirectMessages |
                              GatewayIntents.MessageContent;
        });
        services.AddApplicationCommands();
        services.AddGatewayHandlers(typeof(Program).Assembly);

        IHost host = builder.Build();

        host.AddModules(typeof(Program).Assembly);

        await host.RunAsync();
    }
}