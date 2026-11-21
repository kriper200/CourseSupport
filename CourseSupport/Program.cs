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
builder.Services.AddScoped<ITicketRepository, EfTicketRepository>();
builder.Services.AddScoped<TicketService>();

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
app.MapPost("/api/tickets", CreateTicketAsync).WithName("CreateTicket").WithOpenApi();
app.MapGet("/api/tickets/player/{playerId:long}", GetPlayerTicketsAsync).WithName("GetPlayerTickets").WithOpenApi();
app.MapGet("/api/tickets/{ticketId:long}", GetTicketsAsync).WithName("GetTickets").WithOpenApi();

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


static async Task<IResult> CreateTicketAsync(
    CreateTicketRequest request,
    TicketService ticketService)
{
    var validationResults = new List<ValidationResult>();

    bool isValid = Validator.TryValidateObject(
        request,
        new ValidationContext(request),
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

    var ticket = await ticketService.CreateAsync(
        request.PlayerId,
        request.Subject,
        request.Description);

    return Results.Created(
        $"/api/tickets/{ticket.Id}",
        new
        {
            ticket.Id,
            ticket.PlayerId,
            ticket.Subject,
            ticket.Description,
            Status = ticket.Status.ToString(),
            ticket.CreatedAtUtc
        });
}

static async Task<IResult> GetPlayerTicketsAsync(
    long playerId,
    TicketService ticketService)
{
    if (playerId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "PlayerId должен быть больше нуля."
        });
    }

    var tickets = await ticketService.GetByPlayerIdAsync(playerId);
    var response = new List<object>();

    foreach (var ticket in tickets)
    {
        response.Add(new
        {
            ticket.Id,
            ticket.PlayerId,
            ticket.Subject,
            ticket.Description,
            Status = ticket.Status.ToString(),
            ticket.CreatedAtUtc
        });
    }

    return Results.Ok(response);
}

static async Task<IResult> GetTicketsAsync(long ticketId, TicketService ticketService)
{

    if (ticketId <= 0)
    {
        return Results.BadRequest(new { message = "Такого тикета нет" });
    }

    var ticket = await ticketService.GetByIdAsync(ticketId);

    if (ticket is null)
    {
        return Results.NotFound(new { message = "Тикет не найден" });
    }

    return Results.Ok(new { ticket.Id,
        ticket.PlayerId,
        ticket.Subject,
        ticket.Description,
        status = ticket.Status.ToString(),
        ticket.CreatedAtUtc
        });
}