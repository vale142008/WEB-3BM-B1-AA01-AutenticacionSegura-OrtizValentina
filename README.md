# Sistema Web de Mantenimiento Automotriz — Módulo Integral de Autenticación y Seguridad (AA01)

Módulo real de identidad, autenticación, recuperación de cuenta mediante correo electrónico real y control de acceso por roles desarrollado en **ASP.NET Core MVC (.NET 10)** con **ASP.NET Core Identity**, **Entity Framework Core**, **SQL Server** y **MailKit** bajo una arquitectura lógica de tres capas.

> **Nombre sugerido del repositorio GitHub:**  
> `WEB-[NIVEL/PARALELO]-B1-AA01-AutenticacionSegura-[ApellidoNombre]`  
> Ejemplo: `WEB-3AM-B1-AA01-AutenticacionSegura-PerezJuan`

---

## 1. Arquitectura en Tres Capas y Organización de Proyectos

La solución (`TallerAutomotrizAuth.slnx`) separa estrictamente las responsabilidades por proyecto:

| Proyecto | Capa / Rol | Responsabilidades principales |
| :--- | :--- | :--- |
| **`TallerAutomotriz.Datos`** | Datos | Entidad `ApplicationUser` (hereda de `IdentityUser`), `RoleNames`, `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`), índice único sobre `NormalizedEmail` y migraciones de EF Core para SQL Server. |
| **`TallerAutomotriz.Negocio`** | Negocio y Seguridad Transversal | Interfaces y servicios (`AuthService`, `ProfileService`, `UserAdminService`), `IEmailService`, reglas de negocio (registro público siempre como `Cliente`, bloqueo por intentos fallidos, protección del último administrador activo, validación de tokens de recuperación), `SpanishIdentityErrorDescriber`, `CustomUserClaimsPrincipalFactory`, `IdentityDataSeeder` y configuración de cookies/Identity. |
| **`TallerAutomotriz.Infraestructura`** | Infraestructura de Correo | Implementación real de `IEmailService` (`SmtpEmailService`) con **MailKit** sobre SMTP (`STARTTLS`/`SSL`) para envío a buzones reales. |
| **`TallerAutomotriz.Web`** | Presentación (ASP.NET Core MVC) | Controladores (`AccountController`, `ProfileController`, `AdminUsersController`, `HomeController`), ViewModels con validaciones, vistas Razor con navegación condicional según rol y validación antiforgery automática. Los controladores **no** acceden directamente a `ApplicationDbContext` ni a `UserManager`. |

---

## 2. Requisitos Previos

- **.NET 10 SDK** (`10.0.x`)
- **SQL Server / SQL Server Express** (configurado por defecto para `.\SQLEXPRESS`)
- Herramienta CLI de Entity Framework Core (opcional si se usa el script SQL):
  ```bash
  dotnet tool install --global dotnet-ef --version "10.0.*"
  ```
- Una cuenta SMTP real para pruebas de recuperación de contraseña (por ejemplo Gmail con **Contraseña de aplicación**, Brevo SMTP, Outlook/Office365 o Mailtrap).

---

## 3. Configuración Segura de Secretos (Fuera del Repositorio)

Por seguridad, **`appsettings.json` no contiene contraseñas ni claves SMTP**. Configura los secretos localmente usando **User Secrets** (o variables de entorno en despliegue):

```bash
cd TallerAutomotriz.Web

# 1. Administrador inicial controlado (seeding)
dotnet user-secrets set "SeedUsers:Admin:Email" "admin.taller@ejemplo.com"
dotnet user-secrets set "SeedUsers:Admin:Password" "AdminTaller#2026"
dotnet user-secrets set "SeedUsers:Admin:NombreCompleto" "Administrador General del Taller"

# 2. Cliente ficticio opcional para pruebas iniciales (o regístralo desde /Account/Register)
dotnet user-secrets set "SeedUsers:DemoClient:Email" "cliente.prueba@ejemplo.com"
dotnet user-secrets set "SeedUsers:DemoClient:Password" "ClienteTaller#2026"
dotnet user-secrets set "SeedUsers:DemoClient:NombreCompleto" "Carlos Mendoza (Prueba)"

# 3A. Opción SMTP real (Ejemplo con Gmail usando Contraseña de Aplicación)
dotnet user-secrets set "SmtpSettings:Host" "smtp.gmail.com"
dotnet user-secrets set "SmtpSettings:Port" "587"
dotnet user-secrets set "SmtpSettings:UseSsl" "false"
dotnet user-secrets set "SmtpSettings:Username" "tu-correo@gmail.com"
dotnet user-secrets set "SmtpSettings:Password" "xxxx-xxxx-xxxx-xxxx"
dotnet user-secrets set "SmtpSettings:SenderEmail" "tu-correo@gmail.com"
dotnet user-secrets set "SmtpSettings:SenderName" "Taller Automotriz - Soporte de Acceso"

# 3B. Opción API HTTPS (Resend o Brevo por puerto 443, útil si la red bloquea puertos SMTP 587/465)
dotnet user-secrets set "EmailApiSettings:Provider" "Resend"
dotnet user-secrets set "EmailApiSettings:ApiKey" "re_tu_api_key"
dotnet user-secrets set "EmailApiSettings:SenderEmail" "onboarding@resend.dev"
dotnet user-secrets set "EmailApiSettings:SenderName" "Taller Automotriz - Soporte de Acceso"
```

> **Nota para Gmail:** debes activar la verificación en dos pasos en tu cuenta de Google y generar una **Contraseña de aplicación** (16 caracteres). Nunca uses tu contraseña personal ni subas `secrets.json` a GitHub.

Si usas otra instancia de SQL Server (por ejemplo `(localdb)\mssqllocaldb` o `.\SQLEXPRESS01`), sobrescribe la cadena de conexión en User Secrets:
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=TallerAutomotrizAuthDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
```

---

## 4. Preparación de la Base de Datos en SQL Server

### Opción A: Mediante migraciones de Entity Framework Core
```bash
dotnet ef database update --project TallerAutomotriz.Datos --startup-project TallerAutomotriz.Web
```

### Opción B: Mediante script SQL (SSMS o `sqlcmd`)
1. Ejecuta [`Database/00_CrearBaseDeDatos.sql`](Database/00_CrearBaseDeDatos.sql) para crear la base de datos `TallerAutomotrizAuthDb`.
2. Ejecuta [`Database/01_SchemaIdentity.sql`](Database/01_SchemaIdentity.sql) (script idempotente generado desde las migraciones de EF Core) para crear todas las tablas de ASP.NET Core Identity y el historial de migraciones.

---

## 5. Ejecución del Proyecto

```bash
dotnet run --project TallerAutomotriz.Web --launch-profile https
```

Abre en tu navegador: `https://localhost:7056`

Si el navegador advierte sobre el certificado de desarrollo local HTTPS, confía en el certificado de .NET:
```bash
dotnet dev-certs https --trust
```

---

## 6. Usuarios Ficticios de Prueba

Utiliza únicamente cuentas ficticias o de prueba (no usar datos reales de terceros):

| Rol | Correo sugerido | Contraseña de prueba (configurar en User Secrets) | Cómo se crea |
| :--- | :--- | :--- | :--- |
| **Administrador** | `admin.taller@ejemplo.com` | `AdminTaller#2026` | Seeding controlado al arrancar si `SeedUsers:Admin` está definido en User Secrets. |
| **Cliente** | `cliente.prueba@ejemplo.com` | `ClienteTaller#2026` | Registro público (`/Account/Register`) o `SeedUsers:DemoClient`. |

> El registro público **siempre** asigna el rol `Cliente`. El cliente nunca puede autoasignarse `Administrador`.

---

## 7. Explicación Técnica: Cookies, Sesión y Entorno Local vs. Producción

### A. Cookie de sesión vs. Cookie persistente («Recordarme»)
La cookie de autenticación (`TallerAutomotriz.Auth`) está configurada en `TallerAutomotriz.Negocio/DependencyInjection.cs` con:
- **`HttpOnly = true`**: impide que código JavaScript (`document.cookie`) lea la cookie, mitigando robo de sesión vía XSS.
- **`SecurePolicy = CookieSecurePolicy.Always`**: exige transporte cifrado HTTPS.
- **`SameSite = SameSiteMode.Lax`**: protege frente a ataques CSRF en peticiones de cambio de estado provenientes de otros sitios, permitiendo navegar de regreso desde enlaces externos (como el enlace de recuperación enviado al correo).
- **Sin «Recordarme» (`IsPersistent = false`)**: se emite una **cookie de sesión**. No tiene fecha de caducidad fija en disco (`Expires`/`Max-Age`) y el navegador la descarta al finalizar la sesión del navegador (sujeto a si el navegador tiene activada la opción *"Continuar donde lo dejaste / restaurar pestañas"*, la cual puede preservar cookies de sesión en algunos navegadores modernos). El ticket interno caduca a los 30 minutos de inactividad (`SlidingExpiration = true`).
- **Con «Recordarme» (`IsPersistent = true`)**: se emite una **cookie persistente** con expiración explícita de 7 días (`AuthSecurity:RememberMeDays`), conservando la sesión incluso tras cerrar y reabrir el navegador dentro de ese plazo.
- **Múltiples pestañas vs. Incógnito**: todas las pestañas de un mismo perfil comparten el almacén de cookies del navegador; una ventana de incógnito utiliza un almacén aislado y no hereda la sesión normal.
- **Cierre de sesión (`Logout`)**: se realiza exclusivamente por `POST` protegido con `[ValidateAntiForgeryToken]` y ejecuta `SignOutAsync()`, eliminando la cookie del navegador.
- **Invalidación en tiempo real**: `SecurityStampValidatorOptions.ValidationInterval = 5s` y `OnValidatePrincipal` verifican que el usuario siga activo (`IsActive == true`) y que su `SecurityStamp` no haya rotado (por cambio de rol, deshabilitación o restablecimiento de contraseña).

### B. Desarrollo local vs. Despliegue público
1. **Enlaces de recuperación (`localhost`)**: en desarrollo local, `AccountController` genera enlaces con `https://localhost:7056/Account/ResetPassword?...`. Un enlace `localhost` **solo funciona en el mismo equipo** donde se está ejecutando la aplicación. En producción debe apuntar al dominio público real (ej. `https://taller.tudominio.com/...`) detrás de un certificado TLS válido y proxy inverso con `ForwardedHeaders`.
2. **Gestión de secretos**: en desarrollo se usa `dotnet user-secrets`; en producción se utilizan variables de entorno del servidor/contenedor o un gestor de secretos (Azure Key Vault, AWS Secrets Manager, etc.).
3. **Configuración HTTP/S**: en producción se habilita HSTS y se restringe `AllowedHosts` al dominio oficial.

---

## 8. Controles de Seguridad y Casos Mínimos de Prueba (14/14)

1. **Registro de Cliente válido**: crea usuario en SQL Server con hash PBKDF2 (`PasswordHasher` de Identity) y rol `Cliente`.
2. **Correo duplicado o contraseña débil**: rechazado en servidor con validaciones claras.
3. **Login válido y Logout**: accede a `/Home/PersonalArea`; tras `Logout` no puede volver a entrar sin autenticarse.
4. **Contraseña incorrecta repetida**: mensaje genérico; tras 5 fallos consecutivos bloquea la cuenta por 15 minutos (`LockoutEnd` en SQL Server).
5. **Recuperación por correo real**: envía correo SMTP real mediante MailKit con enlace funcional y token con vigencia de 30 minutos.
6. **Restablecer con token válido**: actualiza contraseña y permite iniciar sesión con la nueva clave.
7. **Token inválido, vencido o reutilizado**: rechazado; al usarse correctamente rota `SecurityStamp`, invalidando el enlace de inmediato.
8. **Cliente entra a `/AdminUsers`**: el servidor responde con HTTP `403` y redirige a `/Account/AccessDenied`.
9. **Administrador cambia rol o estado**: actualiza en SQL Server, rota `SecurityStamp` y aplica cambios en la siguiente petición; protege contra deshabilitar o degradar al último administrador activo.
10. **Cliente intenta autoasignarse Administrador**: formulario de registro no acepta rol y `AdminUsersController` exige `[Authorize(Roles = "Administrador")]`.
11. **Cambio de contraseña con clave actual errónea**: rechazado en `/Profile` (`ChangePasswordAsync`).
12. **Actualizar página y abrir otra pestaña**: la cookie mantiene la sesión en el mismo perfil.
13. **Ventana de incógnito**: no hereda cookies del perfil normal.
14. **«Recordarme» y cierre de sesión**: cookie persistente respeta vigencia de 7 días; `Logout` elimina la cookie e impide continuar accediendo.
