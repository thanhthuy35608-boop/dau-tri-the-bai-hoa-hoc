using System.Text;
using System.Text.Json.Serialization;
using ChemistryCardGame.Application.Ports;
using ChemistryCardGame.Application.Services;
using ChemistryCardGame.Contracts;
using ChemistryCardGame.Core.Decks;
using ChemistryCardGame.Core.Matchmaking;
using ChemistryCardGame.Core.Patterns;
using ChemistryCardGame.Core.Rules;
using ChemistryCardGame.Infrastructure.Data;
using ChemistryCardGame.Infrastructure.Persistence;
using ChemistryCardGame.Infrastructure.Runtime;
using ChemistryCardGame.Infrastructure.Storage;
using ChemistryCardGame.WebApi.Hubs;
using ChemistryCardGame.WebApi.Middleware;
using ChemistryCardGame.WebApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Configuration (supports relative paths & env vars)
var connStr = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=chemistry_game.db";
var dataDir = builder.Configuration["Data:Directory"];
var savesDir = builder.Configuration["Saves:Directory"] ?? Path.Combine(AppContext.BaseDirectory, "saves");

var jwtOptions = new JwtOptions
{
    Issuer = builder.Configuration["Jwt:Issuer"] ?? "ChemistryCardGame",
    Audience = builder.Configuration["Jwt:Audience"] ?? "ChemistryCardGameClient",
    SigningKey = builder.Configuration["Jwt:SigningKey"] ?? "ChemistryCardGame_MI4090_Dev_Key_32Chars_Min!"
};
builder.Services.AddSingleton(jwtOptions);

// Database (SQLite via EF Core, swappable via IPlayerRepository / IMatchRepository)
builder.Services.AddDbContext<AppDbContext>(opt => opt.UseSqlite(connStr));

// Core & Infrastructure Composition Root (DIP / DI)
builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddSingleton<IRandomProvider, CryptoRandomProvider>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();
builder.Services.AddSingleton<ICardCatalogProvider>(_ => new JsonCatalogLoader(dataDir));
builder.Services.AddSingleton<ISaveStorage>(_ => new JsonSaveStorage(savesDir));

builder.Services.AddSingleton<ICardFactory, StandardCardFactory>();
builder.Services.AddSingleton<IEffectFactory>(_ => new DefaultEffectFactory());
builder.Services.AddSingleton<IAiStrategyFactory>(_ => new AiStrategyFactory());
builder.Services.AddSingleton<DeckCatalog>();
builder.Services.AddSingleton<StandardDeckValidator>();
builder.Services.AddSingleton<IDeckShuffler, DeckShuffler>();
builder.Services.AddSingleton<IMatchmakingStrategy, MatchmakingEngine>();
builder.Services.AddSingleton<SynthesisResolver>();
builder.Services.AddSingleton<CombatResolver>();
builder.Services.AddSingleton<EffectResolver>();
builder.Services.AddSingleton<QuestionResolver>();
builder.Services.AddSingleton<TurnManager>();
builder.Services.AddSingleton<MatchViewProjector>();
builder.Services.AddSingleton<MatchSnapshotMapper>();
builder.Services.AddSingleton<IMatchEventPublisher, MatchEventPublisher>();
builder.Services.AddSingleton<IRuleEngine, RuleEngine>();
builder.Services.AddSingleton<IMatchSessionStore, InMemoryMatchSessionStore>();

builder.Services.AddScoped<IPlayerRepository, SqlitePlayerRepository>();
builder.Services.AddScoped<IMatchRepository, SqliteMatchRepository>();
builder.Services.AddScoped<AuthAndProfileService>();
builder.Services.AddScoped<RoomAndMatchmakingService>();
builder.Services.AddScoped<MatchApplicationService>();

builder.Services.AddSingleton<SignalRGameNotifier>();
builder.Services.AddSingleton<IGameNotifier>(sp => sp.GetRequiredService<SignalRGameNotifier>());

builder.Services.AddControllers()
    .AddJsonOptions(opts => opts.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR()
    .AddJsonProtocol(opts => opts.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey))
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/match"))
                    context.Token = accessToken;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(opts =>
{
    opts.AddPolicy("DevCors", policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});
builder.Services.AddHostedService<MatchTimerHostedService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    var publisher = scope.ServiceProvider.GetRequiredService<IMatchEventPublisher>();
    var notifierObserver = scope.ServiceProvider.GetRequiredService<SignalRGameNotifier>();
    publisher.Subscribe(notifierObserver);
}

app.UseMiddleware<DomainExceptionMiddleware>();
app.UseCors("DevCors");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHub<MatchHub>("/hubs/match");
app.MapFallbackToFile("index.html");

app.Run();

public partial class Program { }
