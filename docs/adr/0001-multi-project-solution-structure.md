# ADR-0001: Multi-project solution structure

**Status:** Accepted
**Date:** 2026-05-11

## Context

DesktopPet needs to separate concerns across monitoring, pet display, AI chat, gaming, achievements, and skin management — each with different dependencies and UI requirements. A single monolithic project would make independent development and testing harder.

## Decision

Organize the solution into four layers, each as a separate .NET project:

- **DesktopPet.Core** — Domain logic, EF Core DbContext, repositories, event bus, configuration. No WPF dependency (`net8.0`).
- **DesktopPet.Shared** — Interfaces, models, enums shared across all projects. No dependencies on other projects (`net8.0`).
- **DesktopPet.Application** — WPF host app, DI composition, main window. References Core + all modules.
- **DesktopPet.Modules.\*** — Feature modules (Pet, Monitor, AI, Achievement, Game, Skin). Each references only Core + Shared.

## Consequences

- Core and Shared stay testable without UI infrastructure
- Modules can be developed and compiled independently
- Application layer owns composition, preventing circular dependencies
- Module isolation adds project-file overhead but keeps feature boundaries explicit
