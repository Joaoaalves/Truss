# Quickstart

All packages are on [nuget.org](https://www.nuget.org/packages?q=Truss.).

---

## Package Selection by Layer

A typical Clean Architecture solution has four projects:

| Project | References |
|---|---|
| Domain | `Truss.Domain` |
| Application | `Truss.Application` |
| Infrastructure | `Truss.EntityFrameworkCore` and your EF Core provider |
| Host | Application and Infrastructure |

```
dotnet add src/MyShop.Domain package Truss.Domain
dotnet add src/MyShop.Application package Truss.Application
dotnet add src/MyShop.Infrastructure package Truss.EntityFrameworkCore
```

---

## Composition Root

Registration extensions live in the `Microsoft.Extensions.DependencyInjection` namespace, so no extra usings are required:

```csharp
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddTruss(options =>
{
    options.AddAssembly<CreateUser>();
});

builder.Services.AddTrussEntityFramework<AppDbContext>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
```

`AddTruss` requires at least one assembly. It scans the registered assemblies for command, query and domain event handlers, and for FluentValidation validators. There is no fallback to all loaded assemblies. Discovery is always explicit.

---

## Your First Command

A command, its validator and its handler:

```csharp
public sealed record CreateUser(string Name, string Email) : ICommand<Guid>;

public class CreateUserValidator : AbstractValidator<CreateUser>
{
    public CreateUserValidator()
    {
        RuleFor(c => c.Name).NotEmpty();
        RuleFor(c => c.Email).NotEmpty().EmailAddress();
    }
}

public class CreateUserHandler(IUserRepository users) : ICommandHandler<CreateUser, Guid>
{
    public Task<Guid> Handle(CreateUser command, CancellationToken cancellationToken)
    {
        var user = User.Create(command.Name, command.Email);
        users.Add(user);
        return Task.FromResult(user.Id.Value);
    }
}
```

The handler depends on a repository interface declared in the application layer, never on the `DbContext`. The EF implementation of `IUserRepository` lives in the infrastructure project and is registered in the composition root.

Note what the handler does not do: it does not validate the command, does not call `SaveChangesAsync` and does not dispatch events. The pipeline does all of that.

---

## Sending It

Inject `IDispatcher` wherever requests arrive and send the command:

```csharp
app.MapPost("/users", async (CreateUser command, IDispatcher dispatcher, CancellationToken ct) =>
{
    var id = await dispatcher.Send(command, ct);
    return Results.Created($"/users/{id}", id);
});
```

The execution flow for this request:

1. Validation runs. If it fails, a `RequestValidationException` carrying every failure is thrown and the handler never executes.
2. The handler runs.
3. Domain events raised by aggregates are dispatched.
4. All changes are persisted in a single atomic save.
5. The result is returned.

Turning the two exception types into HTTP responses takes one exception handler; see [Error Responses](pipeline.md#error-responses).

---

## Next Steps

- [Building Blocks](domain.md) covers modeling your domain.
- [Commands & Queries](commands-and-queries.md) covers the messaging model.
- [Pipeline Behaviors](pipeline.md) covers validation, ordering and custom behaviors.
- [Unit of Work](unit-of-work.md) covers the transactional boundary in depth.
