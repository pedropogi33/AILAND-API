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
builder.Services.AddScoped<GeminiService>();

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

// PROD: Set base path for IIS sub-application
app.UsePathBase("/ailandapi");

app.MapOpenApi();

//DEV
//app.UseSwaggerUI(options =>
//{
//    options.SwaggerEndpoint(
//        "/openapi/v1.json",
//        "AILAND API v1");
//});

// PROD: Point Swagger to the updated sub-application openapi endpoint
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/ailandapi/openapi/v1.json", "AILAND API v1");
});

app.UseCors("AllowAILAND");

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapControllers();

app.Run();

