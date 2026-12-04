# CoopWallet · Billetera digital de la Cooperativa Mixta La Esperanza

Proyecto de clase **PMO-0602 Programación Móvil I**. Aplicación Android nativa para que los socios consulten sus cuentas,
transfieran a otros socios con OTP y soliciten préstamos, respaldada por una **API REST propia en Arquitectura Limpia** con **JWT**
(access token de 15 min + refresh token rotativo) y control de acceso por roles.

![Arquitectura](docs/arquitectura.png)

## URLs públicas

| Recurso | URL |
|---|---|
| API | https://coopwallet-api-d347s.azurewebsites.net |
| Swagger | https://coopwallet-api-d347s.azurewebsites.net/swagger |
| Estado | https://coopwallet-api-d347s.azurewebsites.net/health |

Está en planes gratuitos: si lleva rato sin uso, la primera petición puede tardar mientras despiertan la API y la base de datos.

## Estructura del repositorio

```
/api                         API REST (ASP.NET Core .NET 10)
  src/CoopWallet.Domain          Entidades y reglas de negocio (sin dependencias)
  src/CoopWallet.Application     Casos de uso, DTOs, validaciones, interfaces de repositorio
  src/CoopWallet.Infrastructure  EF Core, repositorios, BCrypt, JWT, SMTP, Firebase
  src/CoopWallet.Api             Controladores, middlewares, seguridad, Swagger
  tests/CoopWallet.Tests         xUnit + Moq (36 pruebas: dominio, casos de uso y 401/403)
  db/schema-sqlserver.sql        Script del esquema (SQL Server / Azure SQL)
  .env.example                   Variables de entorno requeridas
/mobile                      App Android (Kotlin, Jetpack Compose, MVVM)
/docs                        Diagrama de arquitectura y colección de Postman
```

## Tecnologías

| Capa | Tecnología |
|---|---|
| API | ASP.NET Core 10, Entity Framework Core 10, FluentValidation, Swashbuckle (Swagger), JwtBearer, BCrypt.Net, MailKit, FirebaseAdmin |
| Base de datos | SQLite (desarrollo, sin instalar nada) · SQL Server / Azure SQL (producción, con migraciones) |
| Pruebas | xUnit, Moq, WebApplicationFactory |
| Móvil | Kotlin, Jetpack Compose, MVVM, Retrofit + OkHttp (Interceptor y Authenticator), EncryptedSharedPreferences, BiometricPrompt, Firebase Cloud Messaging, PdfDocument |

## Usuarios de prueba

Contraseña para todos: **`CoopWallet2026!`**

| Rol | Correo | Datos |
|---|---|---|
| Socio | maria@coopwallet.hn | S-01001 · ahorro 1000010001 |
| Socio | carlos@coopwallet.hn | S-01002 · ahorro 1000010002 |
| Socio | ana@coopwallet.hn | S-01003 · ahorro 1000010003 |
| Oficial de créditos | oficial@coopwallet.hn | — |
| Administrador | admin@coopwallet.hn | — |

Para probar el **registro con verificación de correo** use el socio sin usuario: número **S-01004**, identidad **0101199511223**.

Los datos de ejemplo (socios, cuentas, 60 días de movimientos y 2 solicitudes de préstamo) se cargan automáticamente
al iniciar la API la primera vez (`DbSeeder`, desactivable con `Database__Seed=false`).

## Ejecutar la API en local

Requisitos: [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
cd api
copy .env.example .env        # (Linux/Mac: cp) y cambie Jwt__Key
dotnet restore
dotnet test                   # 36 pruebas
dotnet run --project src/CoopWallet.Api --launch-profile http
```

- Swagger: http://localhost:5080/swagger (botón **Authorize** → pegue el `accessToken` del login).
- Sin SMTP configurado, los códigos OTP se imprimen en la consola de la API con la etiqueta `[EMAIL-DEV]`.
- Postman: importe `docs/CoopWallet.postman_collection.json` (variable `baseUrl`). Los logins guardan los tokens automáticamente.

## Ejecutar la app Android

1. Abra la carpeta `mobile` en **Android Studio** y deje que sincronice Gradle.
2. La URL de la API está en `mobile/gradle.properties` → `API_BASE_URL`. Apunta a la API publicada en Azure.
   Para usar la API local desde el emulador cámbiela por `http://10.0.2.2:5080/` (el localhost de la PC).
3. Ejecute en un emulador con huella configurada (Settings → Security → Fingerprint) o en un teléfono.
4. APK instalable: **Build → Build App Bundle(s) / APK(s) → Build APK(s)** (`mobile/app/build/outputs/apk/`).
5. Notificaciones push (opcional): cree un proyecto en Firebase, agregue la app `hn.coopwallet.app`, copie `google-services.json`
   a `mobile/app/` y configure `Firebase__CredentialsPath` en la API con el JSON de la cuenta de servicio.
   Sin Firebase la app muestra igualmente una notificación local tras cada transferencia.

## Seguridad implementada

| Requisito | Implementación |
|---|---|
| Contraseñas | BCrypt (factor 11). Política: 8+ caracteres, mayúscula, minúscula y número |
| JWT | HS256, access token **15 min**, claims `sub`, `role`, `socio_id`; clave en variable de entorno |
| Refresh token | Aleatorio de 512 bits, se guarda solo su hash SHA-256, **rotativo**; reutilizar uno ya rotado revoca todas las sesiones |
| Logout | Revoca el refresh token en el servidor |
| Roles | `Socio` (solo sus cuentas), `OficialCredito` (solicitudes), `Administrador` (socios y reportes). 401 sin token / 403 sin permiso |
| Bloqueo | 5 contraseñas incorrectas → bloqueo de 15 min; se levanta con recuperación de contraseña o por el administrador |
| Rate limiting | `/api/auth/login` 10 req/min por IP; `forgot-password` y `resend-code` 3 req/min |
| OTP | 6 dígitos, vigencia 5 min, máximo 3 intentos, guardado con hash; usado para verificar correo, transferir y recuperar contraseña |
| Transferencias | Validación de propiedad, saldo, límite diario L 10,000 (hora de Honduras), OTP, `Idempotency-Key` obligatorio, débito y crédito en **una transacción serializable** con control de concurrencia optimista |
| Errores | Middleware global → JSON estándar `{ success, data, message, errors }` con códigos 400/401/403/404/409/422/423/429 |
| App | Tokens en EncryptedSharedPreferences (AES-256), interceptor Bearer, renovación automática en 401, huella digital, HTTP en claro solo hacia el emulador en debug |

## Endpoints

| Método | Ruta | Rol | Respuesta |
|---|---|---|---|
| POST | /api/auth/register | Público | 201 código enviado |
| POST | /api/auth/verify-email | Público | 200 tokens |
| POST | /api/auth/resend-code | Público | 200 |
| POST | /api/auth/login | Público (rate limit) | 200 tokens · 401 · 423 · 429 |
| POST | /api/auth/refresh | Público | 200 nuevos tokens · 401 |
| POST | /api/auth/forgot-password | Público | 200 |
| POST | /api/auth/reset-password | Público | 200 · 422 |
| POST | /api/auth/logout | Autenticado | 200 |
| GET | /api/auth/me | Autenticado | 200 perfil |
| PUT | /api/auth/device-token | Autenticado | 200 (token FCM) |
| GET | /api/cuentas | Socio | 200 cuentas |
| GET | /api/cuentas/{id}/movimientos?desde=&hasta=&page=&pageSize= | Socio (propietario) | 200 paginado · 403 |
| POST | /api/transferencias/otp | Socio | 200 |
| GET | /api/transferencias/limite | Socio | 200 |
| GET | /api/transferencias/destinatario/{numeroCuenta} | Socio | 200 · 404 |
| POST | /api/transferencias (header Idempotency-Key) | Socio | 201 · 200 repetida · 422 |
| GET | /api/transferencias/{id} | Socio (origen/destino) | 200 · 403 |
| POST | /api/prestamos/simular | Socio, Oficial | 200 cuota + tabla |
| POST | /api/prestamos/solicitudes | Socio | 201 |
| GET | /api/prestamos/solicitudes?estado= | Socio (propias), Oficial, Admin | 200 paginado |
| PATCH | /api/prestamos/solicitudes/{id} | Oficial de créditos | 200 · 403 · 422 |
| GET | /api/admin/socios?q= | Administrador | 200 paginado |
| GET | /api/admin/socios/{id} | Administrador | 200 |
| POST | /api/admin/socios | Administrador | 201 |
| PUT | /api/admin/socios/{id} | Administrador | 200 |
| PATCH | /api/admin/socios/{id}/bloqueo | Administrador | 200 |
| GET | /api/admin/transacciones?desde=&hasta=&numeroSocio= | Administrador | 200 reporte |
| GET | /health | Público | 200 |

## Flujo de autenticación

```mermaid
sequenceDiagram
    participant App
    participant API
    participant DB
    App->>API: POST /auth/login (correo, contraseña)
    API->>DB: Buscar usuario, verificar BCrypt, intentos
    API-->>App: accessToken (15 min) + refreshToken
    App->>API: GET /cuentas (Authorization: Bearer access)
    API-->>App: 200
    Note over App,API: 15 minutos después
    App->>API: GET /cuentas (access vencido)
    API-->>App: 401 (X-Token-Expired)
    App->>API: POST /auth/refresh (refreshToken)
    API->>DB: Revocar refresh usado, guardar el nuevo (hash)
    API-->>App: nuevo access + nuevo refresh
    App->>API: Reintenta GET /cuentas
    API-->>App: 200
```

## Modelo entidad-relación

```mermaid
erDiagram
    SOCIO ||--o| USUARIO : "tiene"
    SOCIO ||--|{ CUENTA : "posee"
    CUENTA ||--o{ MOVIMIENTO : "registra"
    CUENTA ||--o{ TRANSFERENCIA : "origen"
    CUENTA ||--o{ TRANSFERENCIA : "destino"
    USUARIO ||--o{ REFRESH_TOKEN : "sesiones"
    USUARIO ||--o{ CODIGO_OTP : "códigos"
    SOCIO ||--o{ SOLICITUD_PRESTAMO : "solicita"
    USUARIO {
        guid Id
        string Email
        string PasswordHash
        string Rol
        bool EmailVerificado
        int IntentosFallidos
        datetime BloqueadoHasta
    }
    SOCIO {
        guid Id
        string NumeroSocio
        string Identidad
        string NombreCompleto
        bool Bloqueado
    }
    CUENTA {
        guid Id
        string Numero
        string Tipo
        decimal Saldo
        guid Version
    }
    MOVIMIENTO {
        guid Id
        string Tipo
        decimal Monto
        decimal SaldoResultante
        datetime Fecha
    }
    TRANSFERENCIA {
        guid Id
        string Referencia
        decimal Monto
        string IdempotencyKey
        datetime Fecha
    }
    SOLICITUD_PRESTAMO {
        guid Id
        string Tipo
        decimal Monto
        int PlazoMeses
        decimal TasaAnual
        string Estado
        string Comentario
    }
    REFRESH_TOKEN {
        guid Id
        string TokenHash
        datetime ExpiraEn
        datetime RevocadoEn
    }
    CODIGO_OTP {
        guid Id
        string Proposito
        string CodigoHash
        datetime ExpiraEn
        int Intentos
    }
```

## Despliegue en Azure (Azure for Students, sin costo)

1. **Base de datos:** Azure SQL Database con la oferta gratuita (*free offer*). Copie la cadena de conexión ADO.NET.
2. **API:** App Service (Linux, plan F1 gratuito), runtime .NET 10.
   ```bash
   cd api
   dotnet publish src/CoopWallet.Api -c Release -o publish
   # Desde VS Code / Visual Studio: clic derecho → Deploy to Web App, o con Azure CLI:
   az webapp deploy --resource-group <rg> --name <app> --src-path publish.zip
   ```
3. En App Service → **Variables de entorno**: `Jwt__Key`, `Database__Provider=SqlServer`, `ConnectionStrings__Default`, `Smtp__*`.
   Agregue `ConnectRetryCount=8;ConnectRetryInterval=10;` a la cadena de conexión: la base gratuita se pausa sin uso y tarda en despertar.
   La API aplica las migraciones automáticamente al arrancar. HTTPS lo provee Azure (`https://<app>.azurewebsites.net`).
   Despliegue actual: base de datos en `francecentral` y API en `norwayeast` (las regiones permitidas dependen de la suscripción de estudiante).
4. Cambie `API_BASE_URL` en `mobile/gradle.properties` y genere el APK.

## Pruebas

```bash
cd api
dotnet test --logger "console;verbosity=normal"
```

36 pruebas: reglas de dominio (saldo, bloqueo por intentos, cálculo de cuota), casos de uso con mocks
(login, refresh rotativo y detección de reutilización, registro, transferencia con OTP / límite / idempotencia,
aprobación de préstamos, bloqueo de socios) y **pruebas de autorización** (`Resolver_ComoSocio_LanzaForbidden`,
`Transferir_DesdeCuentaAjena_LanzaForbidden`, `AdminTransacciones_ComoSocio_Devuelve403`, `GetCuentas_SinToken_Devuelve401`).

## Uso de herramientas de IA

Se utilizó Claude (Anthropic) como asistente para generar la estructura inicial del código, la documentación y las pruebas.
Todo el código fue revisado y comprendido por el grupo (ver anexo del informe técnico).
