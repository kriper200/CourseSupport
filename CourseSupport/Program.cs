using CourseSupport.Data;
using CourseSupport.Components;
using Microsoft.EntityFrameworkCore;
using CourseSupport.Models;
using Microsoft.AspNetCore.Identity;
using CourseSupport.Services;
using CourseSupport.Contracts;
using System.ComponentModel.DataAnnotations;
using System.IdentityModel.Tokens.Jwt;
using CourseSupport.Application.Abstractions;
using CourseSupport.Application.Services;
using CourseSupport.Infrastructure.Persistence;
using CourseSupport.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using CourseSupport.Application.DTOs;
using Microsoft.OpenApi.Models;
using CourseSupport.Infrastructure.OpenDota;


var builder = WebApplication.CreateBuilder(args);
var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey) ||
    string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("Не заданы настройки JWT.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),

            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CourseSupport",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Введи токен в формате: Bearer {токен}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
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
builder.Services.AddHttpClient<IOpenDotaClient, OpenDotaClient>(client =>
{
    client.BaseAddress = new Uri("https://api.opendota.com/api/");
});

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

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
app.MapPost("/api/tickets", CreateTicketAsync).WithName("CreateTicket").WithOpenApi().RequireAuthorization();
app.MapGet("/api/tickets/player/my", GetPlayerTicketsAsync).WithName("GetPlayerTickets").WithOpenApi().RequireAuthorization();
app.MapGet("/api/tickets/{ticketId:long}", GetTicketsAsync).WithName("GetTickets").WithOpenApi().RequireAuthorization();
app.MapGet("/api/tickets/{ticketId:long}/messages", GetTicketMessagesAsync).WithName("GetTicketMessages").WithOpenApi().RequireAuthorization();
app.MapPost("/api/tickets/{ticketId:long}/messages", AddTicketMessageAsync).WithName("AddTicketMessage").WithOpenApi().RequireAuthorization();
app.MapPost("/api/tickets/{ticketId:long}/claim", ClaimTicketAsync).WithName("ClaimTicket").WithOpenApi().RequireAuthorization(policy => policy.RequireRole("Support"));
app.MapGet("/api/tickets/open", GetUnassignedOpenTicketsAsync).WithName("GetUnassignedOpenTickets").WithOpenApi().RequireAuthorization(policy => policy.RequireRole("Support"));
app.MapPatch("/api/tickets/{ticketId:long}/status", ChangeTicketStatusAsync).WithName("ChangeTicketStatus").WithOpenApi().RequireAuthorization(policy => policy.RequireRole("Support"));
app.MapGet("/api/tickets/support/my", GetSupportTicketsAsync).WithName("GetSupportTickets").WithOpenApi().RequireAuthorization(policy => policy.RequireRole("Support"));
app.MapGet("/api/players/me/matches", GetMyMatchesAsync).WithName("GetMyMatches").WithOpenApi().RequireAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapPost("/api/dev/players/{playerId:long}/support", PromotePlayerToSupportForDevelopmentAsync)
        .WithName("PromotePlayerToSupportForDevelopment")
        .WithOpenApi(operation =>
        {
            operation.Security = new List<OpenApiSecurityRequirement>();
            return operation;
        })
        .AllowAnonymous();
}

app.Run();

static async Task<IResult> PromotePlayerToSupportForDevelopmentAsync(
    long playerId,
    IPlayerRepository playerRepository)
{
    if (playerId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID игрока должен быть больше нуля."
        });
    }

    bool updated = await playerRepository.SetRoleAsync(
        playerId,
        PlayerRole.Support);

    if (!updated)
    {
        return Results.NotFound(new
        {
            message = "Игрок с таким ID не найден."
        });
    }

    return Results.Ok(new
    {
        playerId,
        role = PlayerRole.Support.ToString(),
        message = "Игрок назначен саппортом. Войди заново, чтобы получить токен с новой ролью."
    });
}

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
        request.Password,
        request.SteamAccountId);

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

static async Task<IResult> LoginPlayerAsync(LoginRequest request, AuthService authService, IConfiguration configuration)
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
    
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, player.Id.ToString()),
        new Claim(ClaimTypes.Name, player.Nickname),
        new Claim(ClaimTypes.Role, player.Role.ToString())
    };

    var key = new SymmetricSecurityKey(
        Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));

    var credentials = new SigningCredentials(
        key,
        SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: configuration["Jwt:Issuer"],
        audience: configuration["Jwt:Audience"],
        claims: claims,
        expires: DateTime.UtcNow.AddHours(1),
        signingCredentials: credentials);

    var tokenText = new JwtSecurityTokenHandler().WriteToken(token);

    return Results.Ok(new
    {
        AccessToken = tokenText,
        ExpiresAtUtc = token.ValidTo,
        player.Id,
        player.Nickname,
        player.Email,
        Message = "Вход выполнен"
    });
}


static async Task<IResult> CreateTicketAsync(
    CreateTicketRequest request,
    ClaimsPrincipal user,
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
    var playerIdCalm = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    
    if (!long.TryParse(playerIdCalm, out var playerId) || playerId <= 0)
    {
        return Results.Unauthorized();
    }

    var ticket = await ticketService.CreateAsync(playerId, request.Subject, request.Description, request.MatchId);

    return Results.Created(
        $"/api/tickets/{ticket.Id}",
        new
        {
            ticket.Id,
            ticket.PlayerId,
            ticket.AssignedSupportId,
            ticket.Subject,
            ticket.Description,
            Status = ticket.Status.ToString(),
            ticket.CreatedAtUtc
        });
}

static async Task<IResult> GetPlayerTicketsAsync(
    ClaimsPrincipal user,
    TicketService ticketService)
{
    var playerIdClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    
    if (!long.TryParse(playerIdClaim, out var playerId) || playerId <= 0)
    {
        return Results.Unauthorized();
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

static async Task<IResult> GetTicketsAsync(long ticketId, TicketService ticketService, ClaimsPrincipal user, IOpenDotaClient openDotaClient)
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
    
    var userClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    if (!long.TryParse(userClaim, out var userId) || userId <= 0)
    {
        return Results.Unauthorized();
    }
    
    bool isOwner = ticket.PlayerId == userId;
    bool isAssignedSupport = user.IsInRole("Support") && ticket.AssignedSupportId == userId;

    if (!isOwner && !isAssignedSupport)
    {
        return Results.Forbid();
    }
    
    OpenDotaMatchDetailsDto? matchDetails = null;

    if (ticket.MatchId is long matchId)
    {
        matchDetails = await openDotaClient.GetMatchDetailsAsync(matchId);   
    }

    return Results.Ok(new { ticket.Id,
        ticket.PlayerId,
        ticket.Subject,
        ticket.Description,
        status = ticket.Status.ToString(),
        ticket.CreatedAtUtc,
        Match = matchDetails
        });
}

static async Task<IResult> GetTicketMessagesAsync(
    long ticketId,
    TicketService ticketService,
    ClaimsPrincipal user)
{
    if (ticketId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID тикета должен быть больше нуля."
        });
    }

    var ticket = await ticketService.GetByIdAsync(ticketId);

    if (ticket is null)
    {
        return Results.NotFound(new
        {
            message = "Тикет не найден."
        });
    }
    var userClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    if (!long.TryParse(userClaim, out var userId) || userId <= 0)
    {
        return Results.Unauthorized();
    }
    
    bool isOwner = ticket.PlayerId == userId;
    bool isAssignedSupport = user.IsInRole("Support") && ticket.AssignedSupportId == userId;

    if (!isOwner && !isAssignedSupport)
    {
        return Results.Forbid();
    }

    var messages = await ticketService.GetMessagesByTicketIdAsync(ticketId);
    var response = new List<object>();

    foreach (var message in messages)
    {
        response.Add(new
        {
            message.Id,
            message.TicketId,
            message.SenderId,
            message.Content,
            message.CreatedAtUtc
        });
    }

    return Results.Ok(response);
}

static async Task<IResult> AddTicketMessageAsync(
    long ticketId,
    ClaimsPrincipal user,
    SendTicketMessageRequest request,
    TicketService ticketService)
{
    if (ticketId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID тикета должен быть больше нуля."
        });
    }

    var validationResults = new List<ValidationResult>();

    bool isValid = Validator.TryValidateObject(
        request,
        new ValidationContext(request),
        validationResults,
        validateAllProperties: true);

    if (!isValid || string.IsNullOrWhiteSpace(request.Content))
    {
        var errors = new List<string>();

        foreach (var error in validationResults)
        {
            errors.Add(error.ErrorMessage ?? "Некорректные данные");
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            errors.Add("Текст сообщения не должен быть пустым.");
        }

        return Results.BadRequest(new { errors });
    }
    var userClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;

    if (!long.TryParse(userClaim, out var userId) || userId <= 0)
    {
        return Results.Unauthorized();
    }
    
    var ticket = await ticketService.GetByIdAsync(ticketId);

    if (ticket is null)
    {
        return Results.NotFound(new { message = "Тикет не найден." });
    }
    
    bool isPlayerOwner = ticket.PlayerId == userId;

    bool isAssignedSupport =
        user.IsInRole("Support") &&
        ticket.AssignedSupportId == userId;

    if (!isPlayerOwner && !isAssignedSupport)
    {
        return Results.Forbid();
    }

    var message = await ticketService.AddMessageAsync(
        ticketId,   
        userId,
        request.Content);

    if (message is null)
    {
        return Results.NotFound(new
        {
            message = "Тикет не найден."
        });
    }

    return Results.Ok(new
    {
        message.Id,
        message.TicketId,
        message.SenderId,
        message.Content,
        message.CreatedAtUtc
    });
}

static async Task<IResult> ClaimTicketAsync(
    long ticketId,
    ClaimsPrincipal user,
    TicketService ticketService)
{
    if (ticketId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID тикета должен быть больше нуля."
        });
    }

   
    var supportClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    if (!long.TryParse(supportClaim, out var supportId) || supportId <= 0)
    {
        return Results.Unauthorized();
    }

    bool claimed = await ticketService.ClaimTicketAsync(
        ticketId,
        supportId);

    if (!claimed)
    {
        return Results.BadRequest(new
        {
            message = "Тикет не удалось взять. Проверь роль саппорта, статус тикета и лимит незакрытых тикетов."
        });
    }

    return Results.Ok(new
    {
        ticketId,
        supportId,
        message = "Тикет назначен саппорту."
    });
}

static async Task<IResult> GetUnassignedOpenTicketsAsync(
    TicketService ticketService)
{
    var tickets = await ticketService.GetUnassignedOpenAsync();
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

static async Task<IResult> ChangeTicketStatusAsync(long ticketId, ChangeTicketStatusRequest request, TicketService ticketService, ClaimsPrincipal user)
{
    if (ticketId <= 0)
    {
        return Results.BadRequest(new
        {
            message = "ID тикета должен быть больше нуля."
        });
    }

    var validationResults = new List<ValidationResult>();

    bool isValid = Validator.TryValidateObject(
        request,
        new ValidationContext(request),
        validationResults,
        validateAllProperties: true);

    if (!isValid)
    {
        return Results.BadRequest(new
        {
            message = "Укажи корректны статус."
        });
    }

    if (!Enum.TryParse<TicketStatus>(
            request.Status,
            ignoreCase: true,
            out var newStatus) ||
        !Enum.IsDefined(typeof(TicketStatus), newStatus))
    {
        return Results.BadRequest(new
        {
            message = "Такого статуса нет."
        });
    }
    
    var supportClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;

    if (!long.TryParse(supportClaim, out var supportId) || supportId <= 0)
    {
        return Results.Unauthorized();
    }

    bool changed = await ticketService.ChangeStatusAsync(
        ticketId,
        supportId,
        newStatus);

    if (!changed)
    {
        return Results.BadRequest(new
        {
            message = "Статус не изменён. Проверь тикет и назначенного саппорта."
        });
    }

    return Results.Ok(new
    {
        ticketId,
        Status = newStatus.ToString(),
        message = "Статус тикета изменён."
    });
}

static async Task<IResult> GetSupportTicketsAsync(ClaimsPrincipal user, TicketService ticketService)
{
    var supportClaim = user.FindFirst(ClaimTypes.NameIdentifier).Value;
    if (!long.TryParse(supportClaim, out var supportId) || supportId <= 0)
    {
        return Results.Unauthorized();
    }

    var tickets =
        await ticketService.GetActiveTicketsForSupportAsync(supportId);

    if (tickets is null)
    {
        return Results.NotFound(new
        {
            message = "Аккаунт не найден или не является саппортом."
        });
    }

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

static async Task<IResult> GetMyMatchesAsync(
    ClaimsPrincipal user,
    IPlayerRepository playerRepository,
    IOpenDotaClient openDotaClient)
{
    var playerIdClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);

    if (!long.TryParse(playerIdClaim, out var playerId))
    {
        return Results.Unauthorized();
    }

    var player = await playerRepository.GetByIdAsync(playerId);

    if (player is null)
    {
        return Results.NotFound(new { message = "Игрок не найден." });
    }

    if (player.SteamAccountId is null)
    {
        return Results.BadRequest(new
        {
            message = "У аккаунта не указан SteamAccountId."
        });
    }

    var matches = await openDotaClient.GetRecentMatchesAsync(
        player.SteamAccountId.Value);

    return Results.Ok(matches);
}
