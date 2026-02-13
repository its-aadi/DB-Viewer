using DatabaseViewer.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;

var builder = WebApplication.CreateBuilder(args);

// No authentication required - anonymous access enabled

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddScoped<DatabaseService>();
builder.Services.AddSingleton<ToastService>();
builder.Services.AddScoped<AppStateService>();
builder.Services.AddScoped<ThemeService>();
builder.Services.AddScoped<RelationshipService>();
builder.Services.AddScoped<PerformanceService>();
builder.Services.AddScoped<SchemaService>();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStaticFiles();

app.UseRouting();

// No authentication middleware needed - anonymous access

app.MapRazorPages();
app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();

