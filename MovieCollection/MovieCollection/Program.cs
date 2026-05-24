using Microsoft.EntityFrameworkCore;
using MovieCollection.Models;
using MovieCollection.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=movies.db"));

builder.Services.AddControllersWithViews();

var decompressionHandler = new HttpClientHandler
{
    AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate
};

builder.Services.AddHttpClient<TMDBService>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent", "MovieCollectionApp/1.0");
})
.ConfigurePrimaryHttpMessageHandler(() => decompressionHandler);

builder.Services.AddHttpClient<ShikimoriService>(client =>
{
    client.DefaultRequestHeaders.Add("User-Agent", "MovieCollectionApp/1.0");
})
.ConfigurePrimaryHttpMessageHandler(() => decompressionHandler);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute( 
    name: "default",
    pattern: "{controller=Movies}/{action=Index}/{id?}");

app.Run();