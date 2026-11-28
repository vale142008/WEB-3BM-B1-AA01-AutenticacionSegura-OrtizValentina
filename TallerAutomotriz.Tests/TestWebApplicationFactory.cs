using System.Collections.Concurrent;
using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TallerAutomotriz.Datos.Data;
using TallerAutomotriz.Negocio.Interfaces;

namespace TallerAutomotriz.Tests;

public record CapturedEmail(string ToEmail, string NombreCompleto, string ResetUrl, int ExpirationMinutes);

public class CapturingEmailService : IEmailService
{
    public ConcurrentQueue<CapturedEmail> SentEmails { get; } = new();

    public Task SendPasswordResetEmailAsync(
        string toEmail,
        string nombreCompleto,
        string resetUrl,
        int expirationMinutes,
        CancellationToken cancellationToken = default)
    {
        SentEmails.Enqueue(new CapturedEmail(toEmail, nombreCompleto, resetUrl, expirationMinutes));
        return Task.CompletedTask;
    }
}

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestConnectionString =
        "Server=.\\SQLEXPRESS;Database=TallerAutomotrizAuthTestDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    public const string AdminEmail = "admin.test@taller.local";
    public const string AdminPassword = "AdminTest#2026!";

    public CapturingEmailService EmailCapturer { get; } = new();
    private bool _dbPrepared;
    private readonly object _dbLock = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("ConnectionStrings:DefaultConnection", TestConnectionString);
        builder.UseSetting("SeedUsers:Admin:Email", AdminEmail);
        builder.UseSetting("SeedUsers:Admin:Password", AdminPassword);
        builder.UseSetting("SeedUsers:Admin:NombreCompleto", "Administrador de Pruebas");
        builder.UseSetting("AuthSecurity:MaxFailedAccessAttempts", "5");
        builder.UseSetting("AuthSecurity:LockoutMinutes", "15");
        builder.UseSetting("AuthSecurity:SessionTimeoutMinutes", "30");
        builder.UseSetting("AuthSecurity:RememberMeDays", "7");
        builder.UseSetting("AuthSecurity:PasswordResetTokenLifespanMinutes", "30");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(EmailCapturer);

            lock (_dbLock)
            {
                if (!_dbPrepared)
                {
                    using var sp = services.BuildServiceProvider();
                    using var scope = sp.CreateScope();
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    db.Database.EnsureDeleted();
                    db.Database.Migrate();
                    _dbPrepared = true;
                }
            }
        });
    }

    public HttpClient CreateBrowserClient(CookieContainer? cookieContainer = null)
    {
        var client = CreateDefaultClient(new RedirectAndCookieHandler(cookieContainer ?? new CookieContainer()));
        client.BaseAddress = new Uri("https://localhost");
        return client;
    }

    public static string ExtractAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            @"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            throw new InvalidOperationException("No se encontró el token antiforgery en el HTML.");
        }

        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                using var scope = Services.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                db.Database.EnsureDeleted();
            }
            catch
            {
                // Ignorar limpieza en caso de cierre parcial.
            }
        }

        base.Dispose(disposing);
    }

    private sealed class RedirectAndCookieHandler : DelegatingHandler
    {
        private readonly CookieContainer _cookies;

        public RedirectAndCookieHandler(CookieContainer cookies)
        {
            _cookies = cookies;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.RequestUri is not null)
            {
                var cookieHeader = _cookies.GetCookieHeader(request.RequestUri);
                if (!string.IsNullOrEmpty(cookieHeader))
                {
                    request.Headers.Remove("Cookie");
                    request.Headers.Add("Cookie", cookieHeader);
                }
            }

            var response = await base.SendAsync(request, cancellationToken);

            if (request.RequestUri is not null &&
                response.Headers.TryGetValues("Set-Cookie", out var setCookies))
            {
                foreach (var setCookie in setCookies)
                {
                    _cookies.SetCookies(request.RequestUri, setCookie);
                }
            }

            return response;
        }
    }
}
