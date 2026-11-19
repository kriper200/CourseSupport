using CourseSupport.Data;
using CourseSupport.Components;
using Microsoft.EntityFrameworkCore;
using CourseSupport.Models;
using Microsoft.AspNetCore.Identity;
using CourseSupport.Services;
using CourseSupport.Contracts;
using System.ComponentModel.DataAnnotations;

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
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddScoped<IPasswordHasher<Player>, PasswordHasher<Player>>();
builder.Services.AddScoped<CurrentPlayer>();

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
    AppDbContext db,
    IPasswordHasher<Player> passwordHasher)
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

    var email = request.Email.Trim().ToLowerInvariant();

    var existingPlayer = await (
        from player in db.Players
        where player.Email == email
        select player
    ).FirstOrDefaultAsync();

    if (existingPlayer is not null)
    {
        return Results.Conflict(new { message = "Такая почта уже зарегистрирована." });
    }

    var playerToCreate = new Player
    {
        Nickname = request.Nickname.Trim(),
        Email = email
    };

    playerToCreate.PasswordHash = passwordHasher.HashPassword(
        playerToCreate,
        request.Password);

    db.Players.Add(playerToCreate);
    await db.SaveChangesAsync();

    return Results.Created(
        $"/api/players/{playerToCreate.Id}",
        new
        {
            playerToCreate.Id,
            playerToCreate.Nickname,
            playerToCreate.Email
        });
}

static async Task<IResult> LoginPlayerAsync(
    LoginRequest request,
    AppDbContext db,
    IPasswordHasher<Player> passwordHasher)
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

    var email = request.Email.Trim().ToLowerInvariant();

    var player = await (
        from account in db.Players
        where account.Email == email
        select account
    ).FirstOrDefaultAsync();

    if (player is null)
    {
        return Results.Unauthorized();
    }

    var passwordResult = passwordHasher.VerifyHashedPassword(
        player,
        player.PasswordHash,
        request.Password);

    if (passwordResult == PasswordVerificationResult.Failed)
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
