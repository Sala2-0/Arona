using Arona.AppSettings;
using Arona.Commands.Autocomplete;
using Arona.Services;
using Arona.Services.Repositories;
using LiteDB;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Global.Interfaces;
using NetCord;
using NetCord.Gateway;
using NetCord.Hosting.Gateway;
using NetCord.Hosting.Services;
using NetCord.Hosting.Services.ApplicationCommands;
using NetCord.Hosting.Services.Commands;
using NetCord.Hosting.Services.ComponentInteractions;
using NetCord.Services.ApplicationCommands;
using NetCord.Services.ComponentInteractions;

var builder = Host.CreateApplicationBuilder(args);
builder.Services
    .AddDiscordGateway(options =>
    {
        options.Intents = GatewayIntents.GuildMessages |
                          GatewayIntents.MessageContent |
                          GatewayIntents.GuildUsers |
                          GatewayIntents.Guilds;
    })
    .AddApplicationCommands(o =>
    {
        o.TypeReaders.Add(typeof(ClanAutocomplete.Metadata),
            new ClanAutocomplete.TypeReader<ApplicationCommandContext>());
        o.TypeReaders.Add(typeof(PlayerSearchAutocomplete.Metadata),
            new PlayerSearchAutocomplete.TypeReader<ApplicationCommandContext>());
    })
    .AddCommands(options => options.Prefix = "arona?")
    .AddComponentInteractions<ButtonInteraction, ButtonInteractionContext>()
    .AddComponentInteractions<ModalInteraction, ModalInteractionContext>()

    .AddSingleton<HttpClient>()
    .AddSingleton<ILiteDatabase, LiteDatabase>(_ => new LiteDatabase("Filename=AronaData.db; Connection=shared"))
    .AddSingleton<EmbedCreator>()

    .AddTransient<MinimapRenderService>()

    // Repositories
    .AddTransient<IUserRepository, UserRepository>()
    .AddTransient<IClanDataRepository, ClanDataRepository>()

    // In memory cache
    .AddSingleton<InteractionDataCache>()

    // App settings
    .Configure<WargamingSettings>(builder.Configuration.GetSection("Wargaming"))
    .Configure<MinimapRendererSettings>(builder.Configuration.GetSection("MinimapRenderer"));
    
var app = builder.Build();
app.AddModules(typeof(Program).Assembly);

await app.RunAsync();