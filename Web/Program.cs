var builder = WebApplication.CreateBuilder(args);

// Obtiene la cadena desde `appsettings.json` o variables de entorno
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Esto permite servir index.html desde wwwroot

app.UseRouting();

// Redirige "/" a tu index.html
app.MapGet("/", context => {
    context.Response.Redirect("/index.html");
    return Task.CompletedTask;
});

app.Run();
