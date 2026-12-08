# Truss

**Truss** is a lightweight .NET library for building applications with **DDD**, **CQRS** and **Clean Architecture**. It is a base to build on, not a framework to live inside: domain building blocks, an in-process command and query pipeline, and a unit of work that commits itself.

Full documentation: **https://joaoaalves.github.io/Truss**

> APIs are subject to change until v1.

## Packages

| Package | Layer | Purpose |
|---|---|---|
| `Truss.Domain` | Domain | Entities, aggregate roots, value objects, typed ids, business rules, domain events. Zero dependencies. |
| `Truss.Application` | Application | Commands, queries, handlers, dispatcher, pipeline behaviors, validation, the unit of work contract. |
| `Truss.EntityFrameworkCore` | Infrastructure | The EF Core unit of work: domain events dispatched inside the transaction, one atomic save per command. |

## At a glance

```csharp
builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddTruss(options => options.AddAssembly<CreateUser>());
builder.Services.AddTrussEntityFramework<AppDbContext>();
```

```csharp
public sealed record CreateUser(string Name, string Email) : ICommand<Guid>;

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

Validators run before the handler and report every failure at once; domain events raised by the aggregate are dispatched before the save; the unit of work commits after the handler succeeds. The handler does none of it.

## Principles

- **Explicit over implicit.** No hidden conventions, no runtime magic.
- **Minimal dependencies per layer.** The domain layer depends on nothing; the application layer never sees the ORM.
- **Small surface.** Anything that is not DDD, CQRS or the unit of work stays in your code.
- **Failure transparency.** Exceptions propagate with their original stack trace.
