using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Footloose.Catalogo.API.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Conectar Entity Framework Core con PostgreSQL (Supabase)
var connectionString = builder.Configuration.GetConnectionString("SupabaseConnection");
builder.Services.AddDbContext<FootlooseDbContext>(options =>
    options.UseNpgsql(connectionString));

// 2. Habilitar Controladores y OpenAPI (con título, descripción y servidor público)
builder.Services.AddControllers();
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info = new()
        {
            Title = "API FOOTLOOSE - Módulo Catálogo, Búsqueda y Opiniones",
            Version = "v1",
            Description = "API RESTful en .NET 10 conectada a Supabase (PostgreSQL). Implementa los Servicios 1 al 11 sobre 11 tablas del catálogo, promociones, historial de vistas y reseñas."
        };

        document.Servers =
        [
            new() { Url = "https://fuzzy-capybara-gvp76vr4w7xcvjvj-5278.app.github.dev" },
            new() { Url = "/" }
            //new() { Url = "https://psychic-sniffle-jpgq9p7jvrwhp969-5278.app.github.dev" },
            //new() { Url = "/" }
        ];

        return Task.CompletedTask;
    });
});

// 3. Habilitar CORS para pruebas desde Swagger, Scalar o Frontend
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// 4. Documentación OpenAPI: Swagger UI (/swagger) y Scalar (/scalar/v1)
app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Footloose Catálogo API v1");
    options.RoutePrefix = "swagger";
    options.DocumentTitle = "API Footloose - Swagger UI";
});

app.MapScalarApiReference();

app.UseCors("AllowAll");
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseCors("AllowAll");
app.UseAuthorization();

// Endpoint de verificación de estado
app.MapGet("/api/estado", () => Results.Ok(new
{
    estado = "API Footloose activa",
    modulo = "Catálogo, Búsqueda y Opiniones (Servicios 1 al 11)",
    documentacionSwagger = "/swagger",
    documentacionScalar = "/scalar/v1"
}))
.WithTags("Estado")
.WithSummary("Verificar que la API está activa");

app.MapControllers();

app.Run();