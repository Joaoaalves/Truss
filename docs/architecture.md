# Architecture

Truss assumes a Clean Architecture layout, but does not enforce one. Each package is designed for a specific layer, and the dependency direction always points inward.

---

## Layers and Packages

| Layer | Responsibility | Truss package |
|---|---|---|
| Domain | Entities, value objects, domain events, business rules | `Truss.Domain` |
| Application | Commands, queries, handlers, validators, repository interfaces | `Truss.Application` |
| Infrastructure | Persistence, repository implementations, unit of work | `Truss.EntityFrameworkCore` |
| Host | Composition root, transport (HTTP, workers, CLI) | references the three above |

The domain layer depends on nothing but `Truss.Domain`, which itself has zero dependencies. The application layer sees only abstractions: never EF Core, never a database driver. How requests arrive (minimal APIs, controllers, gRPC, a queue consumer) is the host's business; all of them end in `IDispatcher.Send`.

---

## Namespaces

The types you write against daily live at the root of their package, so each layer needs a single using:

- `using Truss.Domain;` gives every domain building block.
- `using Truss.Application;` gives every application contract: requests, handlers, behaviors, the dispatcher interface.

Runtime machinery sits one level down in `Truss.Application.Pipeline`: the dispatcher and the built-in behaviors. Application code rarely opens it; infrastructure and tests do.

Registration extensions (`AddTruss`, `AddTrussEntityFramework`) live in `Microsoft.Extensions.DependencyInjection`, so composition roots need no Truss usings at all.

---

## Execution Model

Every request, command or query, flows through the same pipeline. Behaviors wrap the handler in registration order, with the first registered behavior as the outermost:

```
IDispatcher.Send(request)
    ValidationBehavior        every request that has validators
        UnitOfWorkBehavior    commands only
            IRequestHandler
```

- The dispatcher resolves the handler and behaviors from the current dependency injection scope. In a web application, that is the request scope.
- The `CancellationToken` flows from the caller through every behavior into the handler.
- Dispatch uses a typed invoker cached per request type: reflection happens once per type, never per call.

---

## Commands vs Queries

| Concern | Commands | Queries |
|---|---|---|
| State changes | Yes | Never |
| Unit of work | Automatic commit | Not created |
| Domain events | Dispatched on commit | None |
| Validation | Yes | Yes, when validators exist |
| Handlers per message | Exactly one | Exactly one |

---

## Domain Events

Domain events are raised inside aggregates and dispatched by the unit of work inside the transactional boundary, before persistence. Handlers may modify other aggregates, and every change is committed atomically in a single save.

Side effects that must only happen after a successful commit, such as publishing to a message broker or sending e-mail, are not domain event work. Store them transactionally (an outbox table written in the same save is the usual answer) and deliver them after the commit, with whatever messaging library the application already uses.
