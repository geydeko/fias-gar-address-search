using gar.LoaderApi.Services;
using gar.LoaderApi.Models;
using Microsoft.AspNetCore.Mvc;
using gar.DataAccess;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddTransient<ILoaderService, LoaderService>();
builder.Services.AddSingleton<IDbConnectionFactory, NpgsqlConnectionFactory>();
builder.Services.AddSingleton<DatabaseRepository>();
builder.Services.AddLogging(cfg =>
        {
            cfg.AddConsole();
        });

builder.Services.Configure<DatabaseOptions>(cfg => cfg.ConnectionString = builder.Configuration.GetConnectionString("gar")!);



var app = builder.Build();
var semaphore = new SemaphoreSlim(1);


// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();


app.MapPost("/create", async (ILoaderService loaderService) =>
{
  await SingleExecution(() => loaderService.CreateDatabase());
});

app.MapPost("/initial", async ([FromBody] InitialLoadRequest initialLoadRequest, ILoaderService loaderService) =>
{
    await SingleExecution(() => loaderService.LoadFullArchive(initialLoadRequest));
});

app.MapPost("/cleanup", async(ILoaderService loaderService) =>
{
   await SingleExecution(() => loaderService.CleanupDatabase()); 
});

app.MapPost("/index", async(ILoaderService loaderService) =>
{
    await SingleExecution(() => loaderService.CreateIndexes());  
});

app.MapPost("/update", async ([FromBody] UploadRequest uploadRequest, ILoaderService loaderService) =>
{
    await SingleExecution(() => loaderService.Update(uploadRequest));
});

async Task SingleExecution(Func<Task> method)
{
    if (!await semaphore.WaitAsync(0))
    {
        throw new Exception("Метод уже выполняется. Дождитесь завершения текущей операции.");
    }

    try
    {
        await method();
    }
    finally
    {
        semaphore.Release();
    }
}


app.Run();

