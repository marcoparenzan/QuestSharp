using QuestSharp.Studio.Components;
using QuestSharp.Studio.Services;
using QuestSharp.UI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddQuestSharp(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddScoped<StudioSession>();   // one editing session per browser tab

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseAntiforgery();
app.MapStaticAssets();
app.MapQuestSharpGames();   // the same endpoints as the Player
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
