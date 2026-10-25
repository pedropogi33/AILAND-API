using AILAND.API.Data;
using AILAND.API.Services;
using Microsoft.EntityFrameworkCore;


var builder = WebApplication.CreateBuilder(args);

// Controllers
builder.Services.AddControllers();

// Database
builder.Services.AddDbContext<AilandDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("AilandConnection")));

// Service
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddScoped<EmailVerificationService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<EncryptionService>();

// Built-in OpenAPI
builder.Services.AddOpenApi();

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAILAND", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.MapOpenApi();

app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint(
        "/openapi/v1.json",
        "AILAND API v1");
});

app.UseCors("AllowAILAND");

app.UseHttpsRedirection();

app.MapControllers();

app.Run();