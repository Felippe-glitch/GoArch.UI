# `IoC` layer — Composition Root / DI

> *Composition root* that ties every layer together: registers services, repositories, EF Core,
> Mapster, CORS, JWT, and OpenAPI/Scalar. It's the only layer that knows about all the others.

## Responsibility

- Provide the **`IServiceCollection` extension methods** that the `Api` calls from `Program.cs`
  (`AddCommonServices`, `AddCustomRateLimiter`, etc.).
- Register **DI per context**: domain (`AddDomain`), application (`AddApplication`),
  infra/repositories + EF Core (`AddInfra`).
- Configure cross-cutting integrations: `Config/Cors`, `Config/Auth` (JWT + seeder),
  `Config/Database` (PostgreSQL), `Mapster`, `Scalar` (OpenAPI).

## What lives here

```
IoC/
├─ NativeInjectorBoostraper.cs       # AddCommonServices → AddDomain/AddApplication/AddInfra/...
├─ Config/Database/DatabaseConfig.cs # DbContext + Npgsql connection
├─ Config/Cors/CorsConfig.cs         # CORS policy (origins from env var)
├─ Config/Auth/{JwtConfig,AdminSeeder}.cs
├─ Config/Logging/LogConfig.cs       # Serilog (console + optional OTLP/Loki)
├─ Mapster/MapsterConfig.cs          # global TypeAdapterConfig + IMapper registration
├─ Scalar/…                          # OpenAPI/Bearer security for the docs
└─ Settings/…                        # configuration POCOs (bound from appsettings)
```

## Registration pattern

`AddCommonServices` wires everything together; each layer has its own method, with services/repos
registered as **`Scoped`** (per HTTP request), matching the `DbContext`'s own lifetime:

```csharp
public static IServiceCollection AddDomain(this IServiceCollection s) =>
    s.AddScoped<IUserService, UserService>()
     /* ...one per feature... */;

public static IServiceCollection AddApplication(this IServiceCollection s) =>
    s.AddSingleton<IPasswordHasher, BCryptPasswordHasher>()
     .AddScoped<IAuthAppService, AuthAppService>()
     .AddScoped<IUserAppService, UserAppService>() /* ... */;

public static IServiceCollection AddInfra(this IServiceCollection s, IConfiguration cfg, IHostEnvironment env) =>
    s.AddPostgreSqlContext(cfg, env)
     .AddScoped<IUserRepository, UserRepository>()
     .AddScoped<IUnitOfWork, UnitOfWork>();
```

## Adding a feature means registering 3 lines

1. `AddDomain` → `AddScoped<I<Feature>Service, <Feature>Service>()`.
2. `AddApplication` → `AddScoped<I<Feature>AppService, <Feature>AppService>()`.
3. `AddInfra` → `AddScoped<I<Feature>Repository, <Feature>Repository>()`.

> The `*Configuration` classes (Infra, `IEntityTypeConfiguration<T>`) are discovered automatically
> by `GoArchUIDbContext.OnModelCreating` via `ApplyConfigurationsFromAssembly` — no line-by-line
> registration needed.

## CORS via environment variable (`Config/Cors/CorsConfig.cs`)

> **Only matters in production.** `Program.cs` applies `UseCors` outside `Development`: in dev the
> Angular dev server proxies `/api` to this API (`frontend/proxy.conf.json`), so the browser sees
> everything on the same origin and there's no preflight. Setting `Cors:AllowedOrigins` in
> `appsettings.Development.json` has no effect. The policy is still **registered** in every
> environment (`AddCustomCors`) — registering without applying it is harmless.

Allowed origins (`Cors:AllowedOrigins`) accept **two formats**, useful for deployment:

- **Indexed array** (appsettings or env): `Cors__AllowedOrigins__0=https://a`,
  `Cors__AllowedOrigins__1=https://b`.
- **Single string** separated by `,`/`;` (fallback when the array is empty):
  `Cors__AllowedOriginsCsv=https://a,https://b` (or `Cors__AllowedOrigins=https://a,https://b`).

The trailing slash is stripped automatically (a CORS origin can't end in `/`). If **no** origin is
configured, the browser blocks cross-origin calls — check the env var in that environment.

## E-mail and jobs (`AddEmail`, `AddJobs`)

- `AddEmail` (called by `AddInfra`) binds the `Email` section and picks the sender:
  `Email:Smtp:Host` set → `SmtpEmailSender`; empty in **Development** → `LogEmailSender` (e-mails
  go to the log); empty anywhere else → **startup fails**. `IEmailQueue` → `EmailOutbox` is
  `Scoped`, so queued e-mails share the request's `DbContext` and transaction.
- `AddApplication` binds `Frontend:BaseUrl` with `ValidateOnStart`: e-mail links are built from
  it, so a missing or relative URL stops the API at startup instead of mailing broken links.
- `AddJobs` registers the background jobs from `GoArchUI.Core.Jobs` as hosted services, running
  inside the API process (see that project's README).

## Data Protection keys at rest (`AddInfra`)

The Data Protection key ring (it encrypts the OAuth state and the temporary `External` cookie)
lives in the `data_protection_keys` table, so every instance shares it. Outside **Development** it
must be encrypted there with a certificate, or **startup fails**: in plain text, read access to that
table would be enough to forge the `External` cookie and sign in as anyone "through a provider".

| Setting | Value |
|---|---|
| `DataProtection:Certificate` | the PFX (certificate + private key), base64 |
| `DataProtection:CertificatePassword` | the PFX password |

Generate one (valid for 10 years) and keep it with the other secrets, never in the database:

```bash
openssl req -x509 -newkey rsa:3072 -nodes -days 3650 -subj "/CN=goarch-dataprotection" \
  -keyout dp-key.pem -out dp-cert.pem
openssl pkcs12 -export -inkey dp-key.pem -in dp-cert.pem -out dp.pfx -passout pass:<password>
base64 -w0 dp.pfx        # → DataProtection__Certificate
rm dp-key.pem dp-cert.pem dp.pfx
```

Losing or replacing the certificate only costs the external logins in flight (the keys protect
5-minute data): delete the rows of `data_protection_keys` and the next request writes a new key.
In Development the setting is optional; without it the keys are stored unencrypted.

## Rules
- Every new dependency gets registered here (otherwise DI fails at runtime).
- Secrets (DB, JWT) come from env vars/`appsettings.*` — **never** hardcode them.
