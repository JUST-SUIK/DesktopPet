# ADR-0004: Module-based feature isolation

**Status:** Accepted
**Date:** 2026-05-11

## Context

The application has distinct feature domains (monitoring, pet rendering, AI chat, achievements, mini-games, skins) that could evolve independently. Some require WPF UI (Pet, AI, Game), others are purely logic (Monitor, Achievement). We need a consistent pattern for loading and interacting with feature modules.

## Decision

Each feature is a separate project under `DesktopPet.Modules.*`, implementing the `IModule` interface:

- `IModule` defines `Initialize()` and `Shutdown()`
- Modules are registered in DI in the Application layer's `ConfigureServices`
- The Application layer explicitly calls `Initialize()` on each module in `OnStartup`
- Modules access shared infrastructure (EventBus, Database) only through Core/Shared interfaces
- PetModule receives an optional `IAIService` via constructor injection — modules declare their own dependencies

## Consequences

- Clear feature boundaries; no accidental cross-module coupling
- Modules can be tested in isolation by mocking their dependencies
- Adding a new feature means: new project + implement IModule + register in DI
- Application layer must know about all modules at composition time — no dynamic discovery
- Some modules (Monitor, Achievement) don't need WPF; others do — the net8.0-windows TFM is per-module
