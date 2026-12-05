using Sentinel.Components;
using Sentinel.Services;

// Load .env into process environment before building configuration
DotEnvLoader.Load(Path.Combine(Directory.GetCurrentDirectory(), ".env"));

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddSingleton<RiskScoringEngine>();
builder.Services.AddSingleton<FraudWorkbenchService>();
builder.Services.AddSingleton<TransactionSimulatorService>();
builder.Services.AddSingleton<EntityGraphBuilder>();
builder.Services.AddHttpClient<GeminiCopilotService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStaticFiles();
app.MapStaticAssets();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
