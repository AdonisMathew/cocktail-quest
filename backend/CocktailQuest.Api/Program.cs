using System.Text.Json.Serialization;
using System.Reflection;
using System.Text;
using CocktailQuest.Api.Configuration;
using CocktailQuest.Api.Data;
using CocktailQuest.Api.Models;
using CocktailQuest.Api.Services;
using CocktailQuest.Api.Swagger;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// ---------- Base de datos ----------
// Registra el DbContext en el contenedor de Dependency Injection.
// El connection string ("ConnectionStrings:DefaultConnection") se lee de appsettings.Development.json
// en tu PC y de una variable de entorno en producción.
builder.Services.AddDbContext<CocktailQuestContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// ---------- Autenticación JWT ----------
var jwtSection = builder.Configuration.GetSection(JwtSettings.SectionName);
var jwtSettings = jwtSection.Get<JwtSettings>() ?? new JwtSettings();

// Fallamos al arrancar si falta configuración, en vez de emitir tokens que después no validan.
if (string.IsNullOrWhiteSpace(jwtSettings.Issuer) || string.IsNullOrWhiteSpace(jwtSettings.Audience))
{
    throw new InvalidOperationException("Faltan 'Jwt:Issuer' y/o 'Jwt:Audience' en appsettings.json.");
}

// HMAC-SHA256 necesita una clave de al menos 256 bits (32 caracteres).
if (jwtSettings.Key.Length < 32)
{
    throw new InvalidOperationException(
        "Falta 'Jwt:Key' (mínimo 32 caracteres) en la configuración. " +
        "Agregala en appsettings.Development.json; ver docs/setup-local.md.");
}

builder.Services.Configure<JwtSettings>(jwtSection);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Mantiene los nombres de los claims tal cual vienen en el token ("sub", "email"...).
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = JwtRegisteredClaimNames.UniqueName
        };
    });

builder.Services.AddAuthorization();

// ---------- Servicios propios ----------
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddSingleton<ITokenService, TokenService>();

// Quiz: el umbral de aprobación sale de la sección "Quiz" de appsettings.
// Si el valor no tiene sentido, la API no arranca (mejor enterarse al levantarla).
builder.Services.AddOptions<QuizSettings>()
    .Bind(builder.Configuration.GetSection(QuizSettings.SectionName))
    .Validate(s => s.PorcentajeAprobacion is >= 1 and <= 100,
        "'Quiz:PorcentajeAprobacion' tiene que estar entre 1 y 100.")
    .ValidateOnStart();
builder.Services.AddSingleton<IQuizService, QuizService>();

// Progreso: la curva de niveles sale de la sección "Progreso" de appsettings.
builder.Services.AddOptions<ProgresoSettings>()
    .Bind(builder.Configuration.GetSection(ProgresoSettings.SectionName))
    .Validate(s => s.XpBase is >= 1 and <= 10_000,
        "'Progreso:XpBase' tiene que estar entre 1 y 10000.")
    .ValidateOnStart();
builder.Services.AddSingleton<IProgresoService, ProgresoService>();

// ---------- Límite de intentos ----------
// Frena a quien prueba muchas contraseñas o crea muchos usuarios (ver Services/LimiteIntentos.cs).
builder.Services.AddLimiteIntentos(builder.Configuration);

// ---------- Salud ----------
// GET /health responde "Healthy" si la API está viva. A propósito no consulta la base:
// si lo hiciera, cada chequeo despertaría a Neon y gastaría sus horas gratis.
builder.Services.AddHealthChecks();

// ---------- Controllers ----------
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        // Los enums viajan como texto ("OpcionMultiple") en vez de número (0).
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// ---------- Swagger ----------
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "CocktailQuest API",
        Version = "v1",
        Description = "API de CocktailQuest: aprendé bartending y coctelería al estilo Duolingo."
    });

    // Botón "Authorize" en Swagger UI para probar endpoints protegidos con un JWT.
    options.AddSecurityDefinition(AuthorizeOperationFilter.SchemeName, new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Pegá el token que devuelve POST /api/auth/login (sin la palabra 'Bearer')."
    });
    options.OperationFilter<AuthorizeOperationFilter>();

    // Usa los comentarios /// del código como descripciones en Swagger.
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

var app = builder.Build();

// ---------- Comando "migrar" ----------
// "dotnet CocktailQuest.Api.dll migrar" prepara la base y termina, sin levantar la API.
// Así se actualiza la base en producción: una sola vez por deploy, antes de publicar.
if (args.Contains("migrar"))
{
    await PrepararBaseAsync(app);
    app.Logger.LogInformation("Base lista: migraciones aplicadas y contenido cargado.");
    return;
}

// ---------- Pipeline HTTP ----------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CocktailQuest API v1");
        options.DocumentTitle = "CocktailQuest API";
    });

    // Solo en desarrollo: prepara la base al arrancar, así la local siempre queda al día
    // sin correr "dotnet ef database update".
    await PrepararBaseAsync(app);
}

app.UseHttpsRedirection();

// Antes que todo lo demás: un pedido frenado no llega a la base ni calcula contraseñas.
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Aplica las migraciones pendientes y carga el contenido inicial si la base está vacía.
// Se puede correr todas las veces que haga falta: lo que ya está hecho no se repite.
static async Task PrepararBaseAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<CocktailQuestContext>();
    await db.Database.MigrateAsync();

    // Módulos, lecciones y preguntas (ver Data/ContentSeeder.cs).
    await ContentSeeder.SeedAsync(db, app.Logger);

    // Catálogo de cócteles (ver Data/CatalogoSeeder.cs).
    await CatalogoSeeder.SeedAsync(db, app.Logger);
}
