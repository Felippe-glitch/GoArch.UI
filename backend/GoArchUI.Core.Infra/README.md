# `Infra` layer — Persistence

> Implements the `Domain`'s repository contracts on top of **EF Core** and maps entities to the
> database with the Fluent API (`IEntityTypeConfiguration<T>`). References `Domain`, `App`
> (for `IUnitOfWork`), and `CrossCutting`.

## Responsibility

- **Object-relational mapping** (`*Configuration`): table, columns, keys, conversions.
- **Concrete repositories** (`<Feature>Repository`) that inherit `GenericRepository<T>` and
  implement `Domain`'s `I<Feature>Repository` — they build the LINQ queries and delegate
  pagination/ordering to the generic base.
- The EF Core `DbContext` (`GoArchUIDbContext`) and the `IUnitOfWork` implementation
  (`Common/UnitOfWork.cs`, wrapping `SaveChangesAsync`).

## What lives here

```
Infra/
├─ GoArchUIDbContext.cs                     # DbSets + OnModelCreating (scans *Configuration)
├─ GenericRepository.cs                     # CRUD + pagination/ordering via reflection
├─ Common/UnitOfWork.cs                     # IUnitOfWork.CommitAsync → SaveChangesAsync
├─ Settings/PostgreSqlSettings.cs           # connection string bound from appsettings
├─ Settings/{Email,Smtp}Settings.cs         # sender identity + SMTP server (Email section)
├─ Emails/                                  # e-mail outbox and senders (see below)
└─ <Feature>/
   ├─ Mappers/<Feature>Configuration.cs     # IEntityTypeConfiguration<T> (Fluent API)
   └─ Repository/<Feature>Repository.cs
```

## Patterns (real examples)

### Mapping (EF Core Fluent API)
```csharp
public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(u => u.Login).HasColumnName("login");
        builder.Property(u => u.PasswordHash).HasColumnName("password_hash");
        builder.Property(u => u.Role).HasColumnName("role").HasConversion<int>();
    }
}
```
- Tables/columns in **lowercase snake_case**.
- The `*Configuration` classes are discovered automatically by `GoArchUIDbContext.OnModelCreating`
  via `modelBuilder.ApplyConfigurationsFromAssembly(...)` — no need to register each one manually.
- The schema is versioned with EF Core Migrations (`Migrations/`), applied automatically at
  startup by `MigrateDatabaseAsync` (IoC). After changing a `*Configuration`, generate one from
  `backend/` and **read it before running the API**:
  `dotnet ef migrations add <Name> --project GoArchUI.Core.Infra --startup-project GoArchUI.Core.Api`.

### Concrete repository
```csharp
public class UserRepository(GoArchUIDbContext context)
    : GenericRepository<User>(context), IUserRepository
{
    public async Task<PaginatedResult<User>> FilterAsync(ListUsersFilter filters, int page, int pageSize, string sortBy, SortDirection sortDirection, CancellationToken ct)
    {
        IQueryable<User> query = _context.Users;
        if (filters.Active.HasValue) query = query.Where(u => u.Active == filters.Active.Value);
        return await ListAsync(query, page, pageSize, sortBy, sortDirection); // pagination/ordering in the generic base
    }
}
```
- Each filter is applied **conditionally** (only when set) on top of `_context.Set<T>()`.
- **Never** materialize before filtering (`.ToList()` only happens in the generic base, inside `ListAsync`).

### `GenericRepository<T>`
- Provides `GetAsync/InsertAsync/UpdateAsync/DeleteAsync` (over the `DbContext`) and
  `ListAsync(query, page, pageSize, sortBy, sortDirection)` with **dynamic ordering via
  reflection** (builds an `OrderBy(...)` `Expression` from the column name; falls back to `Id` if
  the field doesn't exist).
- The repository **doesn't commit**: `InsertAsync`/`UpdateAsync` only track the entity on the
  `DbContext`. Committing is the application service's job, via `IUnitOfWork.CommitAsync()`.

## Adding persistence for a feature

1. `Mappers/<Feature>Configuration.cs` — `IEntityTypeConfiguration<Entity>` with `ToTable`,
   `HasKey`, `Property`, relationships.
2. `Repository/<Feature>Repository.cs` — `: GenericRepository<Entity>(context), I<Feature>Repository`
   and implement `FilterAsync(...)`.
3. Register the repo in `IoC` (`AddInfra`) — the `*Configuration` is discovered on its own.
4. Generate a migration (see above), read it, and run the API: it applies pending migrations on startup.

## E-mail (`Emails/`)

| File | Role |
|---|---|
| `Entity/OutboxEmail.cs` + `Mappers/OutboxEmailConfiguration.cs` | `email_outbox` table: e-mails waiting for delivery, with attempts, backoff and outcome. Persistence-only, so it lives here and not in `Domain` |
| `EmailOutbox.cs` | `IEmailQueue`: adds an outbox row to the request's `DbContext`; it's saved by the use case's own `CommitAsync` |
| `SmtpEmailSender.cs` | `IEmailSender` over SMTP with MailKit. Used only by the dispatcher job |
| `LogEmailSender.cs` | Development stand-in when no SMTP host is configured: logs the e-mail instead |

The outbox is what makes e-mail transactional: a rolled-back use case never sends mail, a committed
one never loses it, and requests never wait on the mail server. Bodies are cleared once an e-mail is
sent or given up on, because they may carry single-use links.

## Rules
- No business rules here: a repository only reads/writes. Business rules belong in `Domain`.
- Don't open a transaction here (that's `App`'s job, via `IUnitOfWork`).
