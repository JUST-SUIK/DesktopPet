# ADR-0005: LLM abstraction for AI services

**Status:** Accepted
**Date:** 2026-05-11

## Context

The app features AI chat, smart reminders, emotion-aware interaction, and daily report generation. Initial provider is MiMo (DeepSeek-compatible API), but the design should support switching to Claude API, GPT API, or other providers without rewriting consuming code.

## Decision

Define `IAIService` in DesktopPet.Shared and implement provider-specific adapters:

- `IAIService` exposes chat completion and structured data query methods
- `MiMoAIService` is the current implementation, configured via `appsettings.json` (ApiKey, BaseUrl, Model)
- The provider is selected at DI registration time in the Application layer
- AI module (`AIModule`) and Pet module depend on `IAIService` only

## Consequences

- Adding a new provider = new implementation class + DI config change
- Consuming code never imports a provider-specific SDK
- Provider config lives in `appsettings.json` (`AI.ApiKey`, `AI.BaseUrl`, `AI.Model`)
- The abstraction assumes chat-completion API patterns; providers with radically different interfaces may need adaptation
