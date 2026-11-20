using CourseSupport.Data;
using CourseSupport.Components;
using Microsoft.EntityFrameworkCore;
using CourseSupport.Models;
using Microsoft.AspNetCore.Identity;
using CourseSupport.Services;
using CourseSupport.Contracts;
using System.ComponentModel.DataAnnotations;
using CourseSupport.Application.Abstractions;
using CourseSupport.Application.Services;
using CourseSupport.Infrastructure.Persistence;
using CourseSupport.Infrastructure.Security;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "CourseSupport",
        Version = "v1"
    });
});
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        postgres => postgres.MigrationsAssembly("CourseSupport.Infrastructure")));
builder.Services.AddScoped<IPasswordHasher<Player>, PasswordHasher<Player>>();
builder.Services.AddScoped<CurrentPlayer>();
builder.Services.AddScoped<IPlayerRepository, EfPlayerRepository>();
builder.Services.AddScoped<IPlayerPasswordHasher, IdentityPlayerPasswordHasher>();
builder.Services.AddScoped<AuthService>();

var app = builder.Build();

if (builder.Environment.IsDevelopment())
{
    app.UseSwagger(options =>
    {
        options.SerializeAsV2 = true;
    });

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "v1");
        options.RoutePrefix = "swagger";
    });
}


app.MapPost("/api/auth/register", RegisterPlayerAsync).WithName("RegisterPlayer").WithOpenApi();

app.MapPost("/api/auth/login", LoginPlayerAsync).WithName("LoginPlayer").WithOpenApi();
app.Run();

static async Task<IResult> RegisterPlayerAsync(
    RegisterRequest request,
    AuthService authService)
{
    var validationResults = new List<ValidationResult>();
    var validationContext = new ValidationContext(request);

    bool isValid = Validator.TryValidateObject(
        request,
        validationContext,
        validationResults,
        validateAllProperties: true);

    if (!isValid)
    {
        var errors = new List<string>();

        foreach (var error in validationResults)
        {
            errors.Add(error.ErrorMessage ?? "Некорректные данные");
        }

        return Results.BadRequest(new { errors });
    }

    var player = await authService.RegisterAsync(
        request.Nickname,
        request.Email,
        request.Password);

    if (player is null)
    {
        return Results.Conflict(
            new { message = "Такая почта уже зарегистрирована." });
    }

    return Results.Created(
        $"/api/players/{player.Id}",
        new
        {
            player.Id,
            player.Nickname,
            player.Email
        });
}

static async Task<IResult> LoginPlayerAsync(
    LoginRequest request,
    AuthService authService)
{
    var validationResults = new List<ValidationResult>();
    var validationContext = new ValidationContext(request);

    bool isValid = Validator.TryValidateObject(
        request,
        validationContext,
        validationResults,
        validateAllProperties: true);

    if (!isValid)
    {
        var errors = new List<string>();

        foreach (var error in validationResults)
        {
            errors.Add(error.ErrorMessage ?? "Некорректные данные");
        }

        return Results.BadRequest(new { errors });
    }

    var player = await authService.LoginAsync(
        request.Email,
        request.Password);

    if (player is null)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new
    {
        player.Id,
        player.Nickname,
        player.Email,
        Message = "Вход выполнен"
    });
}
