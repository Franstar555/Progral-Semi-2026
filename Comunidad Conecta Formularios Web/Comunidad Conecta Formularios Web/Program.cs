using System.Threading.RateLimiting;
using Comunidad_Conecta_Formularios_Web.Data;
using Comunidad_Conecta_Formularios_Web.Servicios;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = RespuestasValidacion.CrearRespuesta;
    });

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "ComunidadConecta.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;

        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };

        options.Events.OnValidatePrincipal = SeguridadSesion.ValidarPrincipalAsync;
    });

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(contexto =>
    {
        if (!HttpMethods.IsPost(contexto.Request.Method))
            return RateLimitPartition.GetNoLimiter("libre");

        var ruta = contexto.Request.Path.Value ?? string.Empty;
        var ip = contexto.Connection.RemoteIpAddress?.ToString() ?? "desconocida";

        if (string.Equals(ruta, "/api/auth/login", StringComparison.OrdinalIgnoreCase))
        {
            return RateLimitPartition.GetFixedWindowLimiter($"login:{ip}", _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }

        if (string.Equals(ruta, "/api/usuarios", StringComparison.OrdinalIgnoreCase) &&
            !contexto.User.IsInRole("Administrador"))
        {
            return RateLimitPartition.GetFixedWindowLimiter($"registro:{ip}", _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 20,
                    Window = TimeSpan.FromHours(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                });
        }

        return RateLimitPartition.GetNoLimiter("libre");
    });

    options.OnRejected = async (contexto, cancelacion) =>
    {
        contexto.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

        await contexto.HttpContext.Response.WriteAsJsonAsync(new
        {
            mensaje = "Se alcanzó el número máximo de intentos. Espera unos minutos e inténtalo nuevamente."
        }, cancelacion);
    };
});

builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("ComunidadConecta");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "No se encontró la cadena de conexión 'ComunidadConecta' en appsettings.json.");
}

builder.Services.AddDbContext<ComunidadConectaContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddDbContext<ComunidadConectaScaffoldContext>(options =>
    options.UseSqlServer(connectionString));

var app = builder.Build();

app.UseExceptionHandler(errores =>
{
    errores.Run(async contexto =>
    {
        contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;

        if (contexto.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
        {
            await contexto.Response.WriteAsJsonAsync(new
            {
                mensaje = "Ocurrió un error inesperado en el servidor. Inténtalo nuevamente o contacta al administrador."
            });
            return;
        }

        contexto.Response.ContentType = "text/plain; charset=utf-8";
        await contexto.Response.WriteAsync("Ocurrió un error inesperado. Regresa al inicio e inténtalo nuevamente.");
    });
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    var cabeceras = context.Response.Headers;

    cabeceras["X-Content-Type-Options"] = "nosniff";
    cabeceras["X-Frame-Options"] = "DENY";
    cabeceras["Referrer-Policy"] = "same-origin";
    cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(self)";
    cabeceras["Content-Security-Policy"] =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; " +
        "img-src 'self' data: blob:; font-src 'self' data:; connect-src 'self'; " +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    if (context.Request.Path.StartsWithSegments("/paginas", StringComparison.OrdinalIgnoreCase) ||
        context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase))
    {
        cabeceras["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
        cabeceras["Pragma"] = "no-cache";
        cabeceras["Expires"] = "0";
    }

    await next();
});

app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) &&
        !SeguridadHttp.EsMetodoSeguro(context.Request.Method) &&
        !SeguridadHttp.OrigenPermitido(context.Request))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;

        await context.Response.WriteAsJsonAsync(new
        {
            mensaje = "La solicitud fue rechazada porque no proviene de Comunidad Conecta."
        });
        return;
    }

    await next();
});

app.UseWhen(
    context =>
        !(context.Request.Path.Value ?? string.Empty).EndsWith(
            ".html",
            StringComparison.OrdinalIgnoreCase),
    appBuilder =>
    {
        appBuilder.UseStaticFiles();
    });

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();

var paginasAdministrador = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "inicio.html",
    "donaciones.html",
    "solicitudes.html",
    "ofrecer-ayuda.html",
    "mascotas.html",
    "usuarios.html",
    "categorias.html",
    "habilidades.html",
    "ubicaciones.html",
    "reportes.html",
    "reportes-analiticos.html",
    "actividades.html"
};

var paginasCiudadano = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "inicio-ciudadano.html",
    "oportunidades.html",
    "solicitar-ayuda.html",
    "ofrecer-ayuda-ciudadano.html",
    "donaciones-ciudadano.html",
    "mascotas-ciudadano.html",
    "actividades-ciudadano.html",
    "reportes-ciudadano.html"
};

var paginasCompartidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
{
    "perfil.html"
};

app.MapGet("/paginas/{nombre}", (
    string nombre,
    IWebHostEnvironment environment,
    HttpContext context) =>
{
    if (Path.GetFileName(nombre) != nombre ||
        !string.Equals(Path.GetExtension(nombre), ".html", StringComparison.OrdinalIgnoreCase))
    {
        return Results.NotFound();
    }

    var autenticado = context.User.Identity?.IsAuthenticated == true;
    var esRegistro = nombre.Equals("registro.html", StringComparison.OrdinalIgnoreCase);

    if (esRegistro)
    {
        if (autenticado)
            return Results.Redirect(SeguridadSesion.InicioPorRol(context.User));
    }
    else
    {
        var esPaginaAdministrador = paginasAdministrador.Contains(nombre);
        var esPaginaCiudadano = paginasCiudadano.Contains(nombre);
        var esPaginaCompartida = paginasCompartidas.Contains(nombre);

        if (!esPaginaAdministrador && !esPaginaCiudadano && !esPaginaCompartida)
            return Results.NotFound();

        if (!autenticado)
            return Results.Redirect("/?sesion=requerida");

        if ((esPaginaAdministrador && !context.User.IsInRole("Administrador")) ||
            (esPaginaCiudadano && !context.User.IsInRole("Ciudadano")))
        {
            return Results.Redirect(SeguridadSesion.InicioPorRol(context.User) + "?acceso=denegado");
        }
    }

    var directorioPaginas = Path.GetFullPath(Path.Combine(environment.WebRootPath, "Paginas"));
    var rutaArchivo = Path.GetFullPath(Path.Combine(directorioPaginas, nombre));
    var prefijoDirectorio = directorioPaginas + Path.DirectorySeparatorChar;

    if (!rutaArchivo.StartsWith(prefijoDirectorio, StringComparison.OrdinalIgnoreCase) ||
        !File.Exists(rutaArchivo))
    {
        return Results.NotFound();
    }

    return Results.File(rutaArchivo, "text/html; charset=utf-8");
});

app.MapGet("/", (IWebHostEnvironment environment, HttpContext context) =>
{
    if (context.User.Identity?.IsAuthenticated == true)
        return Results.Redirect(SeguridadSesion.InicioPorRol(context.User));

    var ruta = Path.Combine(environment.WebRootPath, "index.html");
    return Results.File(ruta, "text/html; charset=utf-8");
});

app.Run();
