# Commands & Queries

Truss distinguishes explicitly between:

- **Commands**: state-changing operations, executed inside a unit of work.
- **Queries**: read-only operations, with no transactional participation.
- **Domain event handlers**: reactions to something that happened in the domain.

All contracts live in the `Truss.Application` namespace.

---

## Commands

A command is a record implementing `ICommand<TResult>`, or `ICommand` when there is nothing to return:

```csharp
public sealed record CreateUser(string Name, string Email) : ICommand<Guid>;

public sealed record DeactivateUser(Guid UserId) : ICommand;
```

Each command has exactly one handler:

```csharp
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

The handler takes a repository declared in the application layer, not the `DbContext`: the application project does not reference infrastructure, and that is the point. The EF implementation lives in the infrastructure project and is registered in the composition root.

Command handlers:

- Never call `SaveChangesAsync`. The unit of work commits automatically.
- Never dispatch domain events. The unit of work does.
- Should return ids or DTOs, never entities.

Commands with no result return `Unit`:

```csharp
public class DeactivateUserHandler(IUserRepository users) : ICommandHandler<DeactivateUser>
{
    public async Task<Unit> Handle(DeactivateUser command, CancellationToken cancellationToken)
    {
        var user = await users.GetById(new UserId(command.UserId), cancellationToken);

        BusinessRule.Check(new UserMustExist(user));
        user!.Deactivate();

        return Unit.Value;
    }
}
```

`BusinessRule.Check` is how a handler enforces a rule it can only answer with I/O (existence, uniqueness). Inside an aggregate or a value object, use the protected `CheckRule`; both throw the same `BusinessRuleValidationException` carrying the same rule code.

---

## Queries

A query implements `IQuery<TResult>` and never changes state:

```csharp
public sealed record GetUserById(Guid UserId) : IQuery<UserDto?>;

public class GetUserByIdHandler(IUserRepository users) : IQueryHandler<GetUserById, UserDto?>
{
    public Task<UserDto?> Handle(GetUserById query, CancellationToken cancellationToken)
    {
        return users.FindDto(new UserId(query.UserId), cancellationToken);
    }
}
```

Queries do not create a unit of work and never trigger a commit. Reading is free of transactional overhead.

---

## Dispatching

`IDispatcher` is the single entry point for commands and queries:

```csharp
public class UsersController(IDispatcher dispatcher)
{
    public Task<Guid> Create(CreateUser command, CancellationToken ct)
        => dispatcher.Send(command, ct);
}
```

Dispatch characteristics:

- Handlers and behaviors are resolved from the current scope, so they share the same `DbContext` your request already uses.
- The `CancellationToken` is propagated end to end.
- A missing handler fails immediately with a clear exception naming the request.
- Reflection happens once per request type. Subsequent dispatches are strongly-typed calls on a cached invoker.

---

## Domain Event Handlers

React to domain events by implementing `IDomainEventHandler<TEvent>`:

```csharp
public class OrderPlacedHandler(IDailySummaryRepository summaries) : IDomainEventHandler<OrderPlaced>
{
    public async Task Handle(OrderPlaced domainEvent, CancellationToken cancellationToken)
    {
        var summary = await summaries.Today(cancellationToken);
        summary.RegisterOrder(domainEvent.OrderId);
    }
}
```

Handlers run inside the unit of work, before persistence. Any state they modify is committed atomically with the command. Zero or more handlers may exist per event. See [Unit of Work](unit-of-work.md) for the full dispatch semantics.

---

## Registration

All handlers are discovered from the assemblies registered in `AddTruss`:

```csharp
services.AddTruss(options =>
{
    options.AddAssembly<CreateUser>();
});
```

Using a marker type ensures the correct assembly is scanned. Registration is explicit. Assemblies are never discovered implicitly.

Each request must have exactly one handler. When two handlers claim the same request, `AddTruss` throws at startup naming both, instead of letting the container silently pick the last one. Calling `AddTruss` again for the same assembly is harmless: nothing is registered twice.
