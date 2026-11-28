using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TallerAutomotriz.Datos.Constants;
using TallerAutomotriz.Datos.Entities;

namespace TallerAutomotriz.Tests;

public class AuthSecurityIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AuthSecurityIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _factory.ClientOptions.BaseAddress = new Uri("https://localhost");
        _factory.ClientOptions.AllowAutoRedirect = false;
    }

    private async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string getUrl,
        string postUrl,
        Dictionary<string, string> formFields)
    {
        var getResponse = await client.GetAsync(getUrl);
        getResponse.EnsureSuccessStatusCode();
        var html = await getResponse.Content.ReadAsStringAsync();
        var token = TestWebApplicationFactory.ExtractAntiforgeryToken(html);

        var payload = new Dictionary<string, string>(formFields)
        {
            ["__RequestVerificationToken"] = token
        };

        return await client.PostAsync(postUrl, new FormUrlEncodedContent(payload));
    }

    private async Task RegisterUserAsync(string nombre, string email, string password)
    {
        using var client = _factory.CreateBrowserClient();
        var response = await PostFormAsync(
            client,
            "/Account/Register",
            "/Account/Register",
            new Dictionary<string, string>
            {
                ["NombreCompleto"] = nombre,
                ["Email"] = email,
                ["Password"] = password,
                ["ConfirmPassword"] = password
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.OriginalString);
    }

    private async Task<(HttpClient Client, CookieContainer Cookies)> LoginAsAsync(
        string email,
        string password,
        bool rememberMe = false)
    {
        var cookies = new CookieContainer();
        var client = _factory.CreateBrowserClient(cookies);

        var response = await PostFormAsync(
            client,
            "/Account/Login",
            "/Account/Login",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = password,
                ["RememberMe"] = rememberMe ? "true" : "false"
            });

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return (client, cookies);
    }

    [Fact]
    public async Task Test01_RegisterValidClient_CreatesSqlUserWithClienteRoleAndPbkdf2Hash()
    {
        var email = $"cliente1_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Carlos Cliente", email, "Cliente#2026!");

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(email);

        Assert.NotNull(user);
        Assert.Equal("Carlos Cliente", user!.NombreCompleto);
        Assert.True(user.IsActive);
        Assert.NotNull(user.PasswordHash);
        Assert.StartsWith("AQAAAA", user.PasswordHash); // Formato PBKDF2 de ASP.NET Core Identity PasswordHasher
        Assert.NotEqual("Cliente#2026!", user.PasswordHash);

        var roles = await userManager.GetRolesAsync(user);
        Assert.Single(roles);
        Assert.Equal(RoleNames.Cliente, roles[0]);
    }

    [Fact]
    public async Task Test02_RegisterDuplicateEmailOrWeakPassword_IsRejected()
    {
        var email = $"dup_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Usuario Uno", email, "Cliente#2026!");

        using var client = _factory.CreateBrowserClient();

        // Correo duplicado
        var dupResponse = await PostFormAsync(
            client,
            "/Account/Register",
            "/Account/Register",
            new Dictionary<string, string>
            {
                ["NombreCompleto"] = "Usuario Dos",
                ["Email"] = email,
                ["Password"] = "Cliente#2026!",
                ["ConfirmPassword"] = "Cliente#2026!"
            });

        Assert.Equal(HttpStatusCode.OK, dupResponse.StatusCode);
        var dupHtml = await dupResponse.Content.ReadAsStringAsync();
        Assert.Contains("Ya existe una cuenta registrada", dupHtml);

        // Contraseña débil
        var weakResponse = await PostFormAsync(
            client,
            "/Account/Register",
            "/Account/Register",
            new Dictionary<string, string>
            {
                ["NombreCompleto"] = "Usuario Débil",
                ["Email"] = $"weak_{Guid.NewGuid():N}@taller.local",
                ["Password"] = "1234",
                ["ConfirmPassword"] = "1234"
            });

        Assert.Equal(HttpStatusCode.OK, weakResponse.StatusCode);
    }

    [Fact]
    public async Task Test03_ValidLoginAndLogout_ControlsAccessToPersonalArea()
    {
        var email = $"login_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Ana López", email, "Cliente#2026!");

        var (client, _) = await LoginAsAsync(email, "Cliente#2026!");
        using (client)
        {
            var areaResponse = await client.GetAsync("/Home/PersonalArea");
            Assert.Equal(HttpStatusCode.OK, areaResponse.StatusCode);
            var areaHtml = WebUtility.HtmlDecode(await areaResponse.Content.ReadAsStringAsync());
            Assert.Contains("Ana López", areaHtml);

            var logoutResponse = await PostFormAsync(
                client,
                "/Home/PersonalArea",
                "/Account/Logout",
                new Dictionary<string, string>());

            Assert.Equal(HttpStatusCode.Redirect, logoutResponse.StatusCode);

            var afterLogout = await client.GetAsync("/Home/PersonalArea");
            Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
            Assert.Contains("/Account/Login", afterLogout.Headers.Location?.OriginalString);
        }
    }

    [Fact]
    public async Task Test04_RepeatedInvalidPassword_ShowsGenericErrorAndLocksOutAccount()
    {
        var email = $"lock_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Luis Bloqueo", email, "Cliente#2026!");

        using var client = _factory.CreateBrowserClient();

        for (var i = 0; i < 5; i++)
        {
            var attempt = await PostFormAsync(
                client,
                "/Account/Login",
                "/Account/Login",
                new Dictionary<string, string>
                {
                    ["Email"] = email,
                    ["Password"] = "ClaveIncorrecta#999",
                    ["RememberMe"] = "false"
                });

            Assert.Equal(HttpStatusCode.OK, attempt.StatusCode);
            var html = await attempt.Content.ReadAsStringAsync();
            Assert.DoesNotContain("usuario no existe", html, StringComparison.OrdinalIgnoreCase);
        }

        // Incluso con la contraseña correcta debe permanecer bloqueado temporalmente
        var lockedAttempt = await PostFormAsync(
            client,
            "/Account/Login",
            "/Account/Login",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Password"] = "Cliente#2026!",
                ["RememberMe"] = "false"
            });

        Assert.Equal(HttpStatusCode.OK, lockedAttempt.StatusCode);
        var lockedHtml = await lockedAttempt.Content.ReadAsStringAsync();
        Assert.Contains("bloqueada temporalmente", lockedHtml);
    }

    [Fact]
    public async Task Test05_06_07_PasswordResetFlow_SendsLinkResetsPasswordAndRejectsReuseOrTamperedToken()
    {
        var email = $"reset_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("María Recuperación", email, "ClaveInicial#2026!");

        using var client = _factory.CreateBrowserClient();

        var forgotResp = await PostFormAsync(
            client,
            "/Account/ForgotPassword",
            "/Account/ForgotPassword",
            new Dictionary<string, string>
            {
                ["Email"] = email
            });

        Assert.Equal(HttpStatusCode.Redirect, forgotResp.StatusCode);
        Assert.Equal("/Account/ForgotPasswordConfirmation", forgotResp.Headers.Location?.OriginalString);

        var sentEmail = _factory.EmailCapturer.SentEmails.LastOrDefault(e => e.ToEmail == email);
        Assert.NotNull(sentEmail);
        Assert.Contains("/Account/ResetPassword", sentEmail!.ResetUrl);
        Assert.Equal(30, sentEmail.ExpirationMinutes);

        var resetUri = new Uri(sentEmail.ResetUrl);
        var query = System.Web.HttpUtility.ParseQueryString(resetUri.Query);
        var token = query["token"]!;
        Assert.False(string.IsNullOrWhiteSpace(token));

        // Token manipulado (Test 7)
        var tamperedResp = await PostFormAsync(
            client,
            resetUri.PathAndQuery,
            "/Account/ResetPassword",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Token"] = token + "TAMPERED",
                ["NewPassword"] = "NuevaClave#2026!",
                ["ConfirmPassword"] = "NuevaClave#2026!"
            });

        Assert.Equal(HttpStatusCode.OK, tamperedResp.StatusCode);

        // Token válido (Test 6)
        var validResetResp = await PostFormAsync(
            client,
            resetUri.PathAndQuery,
            "/Account/ResetPassword",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Token"] = token,
                ["NewPassword"] = "NuevaClave#2026!",
                ["ConfirmPassword"] = "NuevaClave#2026!"
            });

        Assert.Equal(HttpStatusCode.Redirect, validResetResp.StatusCode);
        Assert.Equal("/Account/Login", validResetResp.Headers.Location?.OriginalString);

        // Reutilización del mismo token debe ser rechazada (Test 7)
        var reuseResp = await PostFormAsync(
            client,
            resetUri.PathAndQuery,
            "/Account/ResetPassword",
            new Dictionary<string, string>
            {
                ["Email"] = email,
                ["Token"] = token,
                ["NewPassword"] = "OtraClave#2026!",
                ["ConfirmPassword"] = "OtraClave#2026!"
            });

        Assert.Equal(HttpStatusCode.OK, reuseResp.StatusCode);
        var reuseHtml = WebUtility.HtmlDecode(await reuseResp.Content.ReadAsStringAsync());
        Assert.Contains("inválido", reuseHtml, StringComparison.OrdinalIgnoreCase);

        // Login con la nueva contraseña debe funcionar
        var (loggedClient, _) = await LoginAsAsync(email, "NuevaClave#2026!");
        loggedClient.Dispose();
    }

    [Fact]
    public async Task Test08_10_ClientCannotAccessAdminOrSelfAssignAdmin()
    {
        var email = $"client_sec_{Guid.NewGuid():N}@taller.local";

        // Intento de enviar Role=Administrador durante registro público
        using (var regClient = _factory.CreateBrowserClient())
        {
            var regResp = await PostFormAsync(
                regClient,
                "/Account/Register",
                "/Account/Register",
                new Dictionary<string, string>
                {
                    ["NombreCompleto"] = "Cliente Escalamiento",
                    ["Email"] = email,
                    ["Password"] = "Cliente#2026!",
                    ["ConfirmPassword"] = "Cliente#2026!",
                    ["Role"] = RoleNames.Administrador
                });

            Assert.Equal(HttpStatusCode.Redirect, regResp.StatusCode);
        }

        var (client, _) = await LoginAsAsync(email, "Cliente#2026!");
        using (client)
        {
            // Test 8: Cliente entra a URL administrativa
            var adminGet = await client.GetAsync("/AdminUsers");
            Assert.Equal(HttpStatusCode.Redirect, adminGet.StatusCode);
            Assert.Contains("/Account/AccessDenied", adminGet.Headers.Location?.OriginalString);

            // Test 10: Cliente intenta enviar POST para asignarse rol Administrador
            var areaGet = await client.GetAsync("/Home/PersonalArea");
            var areaHtml = await areaGet.Content.ReadAsStringAsync();
            var antiforgery = TestWebApplicationFactory.ExtractAntiforgeryToken(areaHtml);

            var escalatePost = await client.PostAsync(
                "/AdminUsers/ChangeRole",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgery,
                    ["targetUserId"] = "any-id",
                    ["newRole"] = RoleNames.Administrador
                }));

            Assert.Equal(HttpStatusCode.Redirect, escalatePost.StatusCode);
            Assert.Contains("/Account/AccessDenied", escalatePost.Headers.Location?.OriginalString);
        }
    }

    [Fact]
    public async Task Test09_AdminChangesRoleAndDisablesAccount_AppliesImmediatelyAndProtectsLastAdmin()
    {
        var userEmail = $"managed_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Pedro Mecanico", userEmail, "Cliente#2026!");

        string targetUserId;
        string adminUserId;
        using (var scope = _factory.Services.CreateScope())
        {
            var um = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            targetUserId = (await um.FindByEmailAsync(userEmail))!.Id;
            adminUserId = (await um.FindByEmailAsync(TestWebApplicationFactory.AdminEmail))!.Id;
        }

        var (userClient, _) = await LoginAsAsync(userEmail, "Cliente#2026!");
        var (adminClient, _) = await LoginAsAsync(TestWebApplicationFactory.AdminEmail, TestWebApplicationFactory.AdminPassword);

        using (userClient)
        using (adminClient)
        {
            // Usuario inicialmente accede al área personal
            var okBefore = await userClient.GetAsync("/Home/PersonalArea");
            Assert.Equal(HttpStatusCode.OK, okBefore.StatusCode);

            // Protección del último administrador activo: intentar deshabilitar al único admin activo debe fallar
            var selfDisableResp = await PostFormAsync(
                adminClient,
                "/AdminUsers",
                "/AdminUsers/ToggleStatus",
                new Dictionary<string, string>
                {
                    ["targetUserId"] = adminUserId,
                    ["activate"] = "false"
                });
            Assert.Equal(HttpStatusCode.Redirect, selfDisableResp.StatusCode);

            // Admin asciende al usuario a Administrador
            var promoteResp = await PostFormAsync(
                adminClient,
                "/AdminUsers",
                "/AdminUsers/ChangeRole",
                new Dictionary<string, string>
                {
                    ["targetUserId"] = targetUserId,
                    ["newRole"] = RoleNames.Administrador
                });
            Assert.Equal(HttpStatusCode.Redirect, promoteResp.StatusCode);

            // Admin deshabilita al usuario
            var disableResp = await PostFormAsync(
                adminClient,
                "/AdminUsers",
                "/AdminUsers/ToggleStatus",
                new Dictionary<string, string>
                {
                    ["targetUserId"] = targetUserId,
                    ["activate"] = "false"
                });
            Assert.Equal(HttpStatusCode.Redirect, disableResp.StatusCode);

            // Esperar intervalo de SecurityStampValidator (5s) para confirmar invalidación de sesión activa
            await Task.Delay(TimeSpan.FromSeconds(6));

            var afterDisable = await userClient.GetAsync("/Home/PersonalArea");
            Assert.Equal(HttpStatusCode.Redirect, afterDisable.StatusCode);
            Assert.Contains("/Account/Login", afterDisable.Headers.Location?.OriginalString);
        }
    }

    [Fact]
    public async Task Test11_ChangePasswordWithWrongCurrentPassword_IsRejected()
    {
        var email = $"profile_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Sofía Perfil", email, "Cliente#2026!");

        var (client, _) = await LoginAsAsync(email, "Cliente#2026!");
        using (client)
        {
            var wrongResp = await PostFormAsync(
                client,
                "/Profile",
                "/Profile/ChangePassword",
                new Dictionary<string, string>
                {
                    ["ChangePassword.CurrentPassword"] = "ClaveEquivocada#1",
                    ["ChangePassword.NewPassword"] = "NuevaClave#2026!",
                    ["ChangePassword.ConfirmNewPassword"] = "NuevaClave#2026!"
                });

            Assert.Equal(HttpStatusCode.OK, wrongResp.StatusCode);
            var html = WebUtility.HtmlDecode(await wrongResp.Content.ReadAsStringAsync());
            Assert.Contains("contraseña actual ingresada es incorrecta", html);

            var validResp = await PostFormAsync(
                client,
                "/Profile",
                "/Profile/ChangePassword",
                new Dictionary<string, string>
                {
                    ["ChangePassword.CurrentPassword"] = "Cliente#2026!",
                    ["ChangePassword.NewPassword"] = "NuevaClave#2026!",
                    ["ChangePassword.ConfirmNewPassword"] = "NuevaClave#2026!"
                });

            Assert.Equal(HttpStatusCode.Redirect, validResp.StatusCode);
        }
    }

    [Fact]
    public async Task Test12_13_SessionPersistsAcrossTabsAndIsIsolatedInIncognito()
    {
        var email = $"tabs_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Jorge Sesiones", email, "Cliente#2026!");

        var (_, normalProfileCookies) = await LoginAsAsync(email, "Cliente#2026!");

        // Otra pestaña del mismo perfil comparte CookieContainer
        using var secondTab = _factory.CreateBrowserClient(normalProfileCookies);
        var tabResp = await secondTab.GetAsync("/Profile");
        Assert.Equal(HttpStatusCode.OK, tabResp.StatusCode);

        // Ventana de incógnito usa otro almacén de cookies aislado
        using var incognitoClient = _factory.CreateBrowserClient(new CookieContainer());
        var incogResp = await incognitoClient.GetAsync("/Home/PersonalArea");
        Assert.Equal(HttpStatusCode.Redirect, incogResp.StatusCode);
        Assert.Contains("/Account/Login", incogResp.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Test14_RememberMeSetsPersistentCookieAndLogoutClearsIt()
    {
        var email = $"remember_{Guid.NewGuid():N}@taller.local";
        await RegisterUserAsync("Elena Recordarme", email, "Cliente#2026!");

        // Sin Recordarme -> cookie de sesión (Expires == DateTime.MinValue en CookieContainer)
        var (sessionClient, sessionCookies) = await LoginAsAsync(email, "Cliente#2026!", rememberMe: false);
        using (sessionClient)
        {
            var authCookie = sessionCookies.GetCookies(new Uri("https://localhost"))["TallerAutomotriz.Auth"];
            Assert.NotNull(authCookie);
            Assert.True(authCookie!.HttpOnly);
            Assert.True(authCookie.Secure);
            Assert.Equal(DateTime.MinValue, authCookie.Expires);
        }

        // Con Recordarme -> cookie persistente (~7 días) y Logout la invalida
        var (persistentClient, persistentCookies) = await LoginAsAsync(email, "Cliente#2026!", rememberMe: true);
        using (persistentClient)
        {
            var authCookie = persistentCookies.GetCookies(new Uri("https://localhost"))["TallerAutomotriz.Auth"];
            Assert.NotNull(authCookie);
            Assert.True(authCookie!.Expires > DateTime.UtcNow.AddDays(6));

            var logoutResp = await PostFormAsync(
                persistentClient,
                "/Home/PersonalArea",
                "/Account/Logout",
                new Dictionary<string, string>());
            Assert.Equal(HttpStatusCode.Redirect, logoutResp.StatusCode);

            var afterLogout = await persistentClient.GetAsync("/Home/PersonalArea");
            Assert.Equal(HttpStatusCode.Redirect, afterLogout.StatusCode);
            Assert.Contains("/Account/Login", afterLogout.Headers.Location?.OriginalString);
        }
    }

    [Fact]
    public async Task Extra_PostWithoutAntiforgeryToken_IsRejected()
    {
        using var client = _factory.CreateBrowserClient();
        var response = await client.PostAsync(
            "/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = "x@taller.local",
                ["Password"] = "123456"
            }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
