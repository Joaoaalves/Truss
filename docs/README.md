# Introduction

**Truss** is a lightweight .NET library for building applications with **Domain-Driven Design**, **CQRS** and **Clean Architecture**.

In structural engineering, a truss is a frame of connected members that only carries load as a whole. Truss applies the same idea to software: a few small, explicit building blocks that hold the structure up, so application code can focus on the domain. It is a base to build on, not a framework to live inside: no hosting model, no scaffolding, no opinions about your web layer, transport or database.

What it carries for you:

- Commands validate themselves. Every failure is collected and reported at once.
- The unit of work commits itself. Handlers never touch transactions.
- Domain events are dispatched at the right moment: inside the transactional boundary, before persistence.
- Failures are transparent. Exceptions propagate with their original stack trace.

---

## Design Intent

- **Explicit over implicit.** No hidden conventions and no implicit discovery. Assemblies are registered explicitly and behaviors execute in a documented order.
- **Minimal dependencies per layer.** The domain layer depends on nothing. The application layer never sees the ORM.
- **No runtime magic.** Dispatch uses a typed invoker cached per request type. There is no `dynamic` and no per-call reflection.
- **Small surface.** Anything that is not DDD, CQRS or the unit of work stays out of the library and in your code.

---

## Packages

| Package | Layer | Purpose | Dependencies |
|---|---|---|---|
| `Truss.Domain` | Domain | Entities, aggregate roots, value objects, typed ids, business rules, domain events. | None |
| `Truss.Application` | Application | Commands, queries, handlers, dispatcher, pipeline behaviors, validation, the unit of work contract. | `Truss.Domain`, FluentValidation, `Microsoft.Extensions.DependencyInjection.Abstractions` |
| `Truss.EntityFrameworkCore` | Infrastructure | The EF Core unit of work: domain events dispatched before a single atomic save. | `Truss.Application`, `Microsoft.EntityFrameworkCore` |

Each layer references only the package it needs. See [Architecture](architecture.md) for the full picture.

---

## For AI Assistants

[llms.txt](https://joaoaalves.github.io/Truss/llms.txt) is a curated index of these pages, [llms-full.txt](https://joaoaalves.github.io/Truss/llms-full.txt) is the whole documentation in a single file, and every page is fetchable as plain Markdown at its .md URL.

---

## Status

Truss 0.x is published on [nuget.org](https://www.nuget.org/packages?q=Truss.). APIs may still change until v1.
