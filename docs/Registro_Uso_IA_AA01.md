# Registro de Uso de IA, Prompts y Fuentes Consultadas — AA01

**Asignatura:** Programación Web I — Presencial  
**Actividad:** AA01 — Actividad Autónoma: Módulo integral de autenticación y seguridad (Caso: Mantenimiento Automotriz)  
**Estudiante:** *[Completar con Apellido y Nombre]*  
**Paralelo:** *[3AM / 3BM / 3AN]*  
**Repositorio:** `WEB-[NIVEL/PARALELO]-B1-AA01-AutenticacionSegura-[ApellidoNombre]`

---

## 1. Herramienta de IA Utilizada

- **Herramienta:** Antigravity (asistente de programación agéntico basado en Gemini, Google DeepMind).
- **Modalidad de uso:** Apoyo en diseño de arquitectura en tres capas, generación inicial de código ASP.NET Core MVC + Identity, redacción de pruebas de integración y verificación de compilación/migraciones.

---

## 2. Registro de Prompts y Finalidad

| N.º | Prompt resumido / instrucción dada a la IA | Finalidad | Componentes apoyados |
| :---: | :--- | :--- | :--- |
| 1 | *"Necesito ayuda para implementar el trabajo AA01 cumpliendo todos los requisitos del PDF: módulo integral de autenticación y seguridad para Mantenimiento Automotriz en 3 capas."* | Planificar la solución ASP.NET Core MVC con separación lógica en capas, SQL Server, Identity, MailKit y cookies seguras. | Estructura completa (`TallerAutomotriz.Datos`, `TallerAutomotriz.Negocio`, `TallerAutomotriz.Infraestructura`, `TallerAutomotriz.Web`). |
| 2 | *"Configurar ASP.NET Core (.NET 10), instancia local .\SQLEXPRESS y envío real SMTP con MailKit."* | Ajustar la tecnología al entorno disponible del estudiante sin credenciales embebidas en el repositorio. | `ApplicationDbContext`, `DependencyInjection`, `SmtpEmailService`, `appsettings.json`, `User Secrets`. |
| 3 | *"Implementar pruebas automatizadas que validen los 14 casos mínimos de prueba y documentación para entrega."* | Verificar flujo real de registro, login, bloqueo por intentos fallidos, recuperación con token de un solo uso, roles, cookies y antiforgery. | `TallerAutomotriz.Tests`, `Database/*.sql`, `README.md`. |

---

## 3. Correcciones y Verificaciones Propias Realizadas

1. **Ajuste de firma de `MailKit 5.0.0`**: Al compilar la capa de infraestructura, `SmtpClient.SendAsync` arrojó error `CS1503` porque en MailKit 5 el método de extensión `SendAsync(MimeMessage, CancellationToken)` pertenece al espacio de nombres `MailKit` (`IMailTransportExtensions`). Se agregó `using MailKit;` y se verificó compilación limpia (`0 advertencias, 0 errores`).
2. **Alineación con puerto HTTPS y `CookieSecurePolicy.Always`**: Se reordenó `Properties/launchSettings.json` para iniciar por defecto en `https://localhost:7056`, garantizando que las cookies configuradas con `SecurePolicy = CookieSecurePolicy.Always` funcionen correctamente en navegador local.
3. **Verificación de protección del último administrador y sesiones activas**: Se revisó `UserAdminService` y `OnValidatePrincipal` en `DependencyInjection.cs` para comprobar que el cambio de rol o deshabilitación de una cuenta rote el `SecurityStamp` e invalide sesiones activas en 5 segundos, y que no sea posible deshabilitar ni degradar al último administrador activo.
4. **Verificación manual de envío de correo real**: *[Completar al momento de probar con tu cuenta SMTP en User Secrets: indicar proveedor usado, ej. Gmail con contraseña de aplicación, y confirmar recepción en buzón real sin exponer el token completo en evidencias].*
5. **Verificación en navegador (pestañas, incógnito y «Recordarme»)**: *[Completar tras probar en navegador real: refresco de página, segunda pestaña, ventana de incógnito y cierre tras usar «Recordarme»].*

---

## 4. Fuentes Consultadas (Documentación Oficial)

1. **Microsoft Learn — Introduction to Identity on ASP.NET Core:**  
   https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity
2. **Microsoft Learn — Configure ASP.NET Core Identity (Password, Lockout, Token lifespan):**  
   https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-configuration
3. **Microsoft Learn — Cookie authentication & SameSite / HttpOnly / Secure:**  
   https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie
4. **Microsoft Learn — Safe storage of app secrets in development (User Secrets):**  
   https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets
5. **Microsoft Learn — Anti-Request Forgery (XSRF/CSRF) in ASP.NET Core:**  
   https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery
6. **Microsoft Learn — Role-based authorization in ASP.NET Core:**  
   https://learn.microsoft.com/en-us/aspnet/core/security/authorization/roles
7. **MailKit Official Documentation (SMTP & MimeKit):**  
   https://github.com/jstedfast/MailKit
