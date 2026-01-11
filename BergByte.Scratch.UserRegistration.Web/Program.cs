using BergByte.Scratch.UserRegistration.Core.Helpers;
using BergByte.Scratch.UserRegistration.Core.Models;
using BergByte.Scratch.UserRegistration.Core.Services;
using BergByte.Scratch.UserRegistration.Web.Components;
using BergByte.Scratch.UserRegistration.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<BrotherRasterService>();
builder.Services.AddSingleton<PrintQueueService>();
builder.Services.AddSingleton<IClassSelectionService, ClassSelectionService>();
builder.Services.AddHostedService<ClassCleanupBackgroundService>();
builder.Services.AddHttpClient<IScratchClient, ScratchClient>();
builder.Services.AddSingleton<LabelRenderer>();
builder.Services.AddSingleton<IProfanityFilter, ProfanityFilter>();
builder.Services.Configure<WledConfig>(builder.Configuration.GetSection("Wled"));
builder.Services.AddHttpClient<IWledService, WledService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
