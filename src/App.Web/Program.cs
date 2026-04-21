using HybridSearch.Web.Components;
using HybridSearch.Web;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddHttpClient("search-api", client =>
{
    client.BaseAddress = new Uri(builder.Configuration["SearchApi:BaseUrl"] ?? "http://localhost:5006");
});
builder.Services.AddScoped<SearchApiClient>();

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
var pdfRoot = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "storage", "pdfs"));
Directory.CreateDirectory(pdfRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(pdfRoot),
    RequestPath = "/storage/pdfs"
});

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
