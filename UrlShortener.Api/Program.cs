using UrlShortener.Application;
using UrlShortener.Application.Options;
using UrlShortener.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


// these are my dependency injection abstractions present in other project libraries.
builder.Services.AddApplication();
builder.Services.AddInfrastructure(
    builder.Configuration);

// we are configuring base url by setting it up from here
builder.Services.Configure<UrlShortenerOptions>(
    builder.Configuration.GetSection(
        UrlShortenerOptions.SectionName));

builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapHealthChecks("/health");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

// adding inline middleware

app.Use(async (context, next) =>
{
    var instanceId = builder.Configuration["InstanceId"] ?? Environment.MachineName;
    context.Response.Headers["X-Instance-Id"] = instanceId;

    await next(context);
});

app.MapControllers();

app.Run();
