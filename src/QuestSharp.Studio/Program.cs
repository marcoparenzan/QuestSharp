using QuestSharp.Platform;
using QuestSharp.Studio.Components;
using QuestSharp.Studio.Services;
using QuestSharp.UI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddQuestSharp(builder.Configuration, builder.Environment.ContentRootPath);
// platform games (folder games/), edited by the Platform rooms page
builder.Services.AddSingleton(new GameCatalog(builder.Configuration["QuestSharp:GamesRoot"] ?? GameCatalog.FindRoot(builder.Environment.ContentRootPath)));
builder.Services.AddScoped<StudioSession>();   // one editing session per browser tab

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseAntiforgery();
app.MapStaticAssets();
app.MapStoryAssets();   // the same asset endpoint as the Player: /stories/{story}/assets/{path}
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
