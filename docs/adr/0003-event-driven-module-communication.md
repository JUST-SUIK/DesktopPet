# ADR-0003: Event-driven module communication

**Status:** Accepted
**Date:** 2026-05-11

## Context

Modules (Monitor, Pet, AI) need to react to each other's state changes — e.g., Monitor detects app change → Pet shows reaction. Direct coupling between modules would defeat the purpose of the multi-project structure.

## Decision

Implement an in-process **EventBus** using the publish-subscribe pattern:

- `IEventBus` defines `Publish<T>`, `Subscribe<T>`, `Unsubscribe<T>` where `T : IEvent`
- Events are plain objects (e.g., `AppChangedEvent`, `UserLeftEvent`, `UserReturnedEvent`)
- EventBus is a singleton registered in DI, shared across all modules
- Handlers execute inline on the publisher's thread; exception isolation per handler

## Consequences

- Loose coupling: Monitor doesn't know about Pet, Pet doesn't know about Monitor
- New modules can react to existing events without modifying event producers
- In-process pub-sub is simple and sufficient; no need for a message broker
- Inline execution means handlers should be lightweight; heavy work should dispatch to background threads
- No event persistence — events are lost if no subscriber is registered at publish time
