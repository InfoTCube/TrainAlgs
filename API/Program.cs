using API.Data;
using API.Entities;
using API.Extensions;
using API.Middlewares;
using API.SignalR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddIdentityServices();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionMiddleware>();

app.UseHttpsRedirection();

// In production the client is in wwwroot. It has to ask whether a file changed, or it would look for scripts of an old version.
var clientFiles = new StaticFileOptions { OnPrepareResponse = file => file.Context.Response.Headers.CacheControl = "no-cache" };
app.UseStaticFiles(clientFiles);
app.UseRouting(); // after the files, as the fallback below matches their addresses too

app.UseCors(policy => policy.AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()
    .WithOrigins(app.Configuration["ClientUrl"]!));

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter(); // after authentication, as it counts by user

app.MapControllers();
app.MapHub<PresenceHub>("hubs/presence");
app.MapFallback("api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("{**path}", "index.html", clientFiles); // the client's own pages, usernames in them may have dots

// Whatever fails here stops the API, as it can't work with a wrong database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    await services.GetRequiredService<DataContext>().Database.MigrateAsync();
    await Seed.SeedRoles(services.GetRequiredService<RoleManager<AppRole>>());
    await Seed.MakeAdmin(services.GetRequiredService<UserManager<AppUser>>(), app.Configuration["AdminUsername"], app.Logger);
}

await app.RunAsync();

