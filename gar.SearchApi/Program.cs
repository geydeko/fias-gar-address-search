using gar.DataAccess;
using gar.SearchApi.Services;
using gar.SearchApi.Models;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod());
});

builder.Services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
builder.Services.AddTransient<ISuggestionService, SuggestionService>();
builder.Services.AddTransient<AddressRepository>();
builder.Services.AddLogging(cfg =>
        {
            cfg.AddConsole();
        });

builder.Services.Configure<DatabaseOptions>(cfg => cfg.ConnectionString = builder.Configuration.GetConnectionString("gar")!);


var app = builder.Build();
app.UseCors();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

//app.UseHttpsRedirection();

app.MapPost("/suggest", async ([FromBody] DaDataSuggestionRequest request, ISuggestionService searchService) =>
{
    return await searchService.Suggest(request.Query);
});

app.Run();
