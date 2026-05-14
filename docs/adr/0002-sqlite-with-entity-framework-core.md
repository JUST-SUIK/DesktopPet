# ADR-0002: SQLite with Entity Framework Core

**Status:** Accepted
**Date:** 2026-05-11

## Context

The app needs to persist monitoring data (app usage, website visits, user away logs), chat history, emotion logs, daily reports, and achievements locally. Requirements: zero external database server, single-file storage, cross-process safety, and easy schema evolution.

## Decision

Use **SQLite** via **Entity Framework Core 8** as the local data store.

- EF Core provides migrations, LINQ queries, and change tracking without raw SQL
- SQLite requires no installation or service management
- Connection string defaults to `Data Source=DesktopPet.db` in the app directory
- Key entities: `AppUsage`, `WebsiteVisit`, `UserAway`, `EmotionLog`, `DailyReport`, `ChatHistory`, `Achievement`

## Consequences

- Single-file database, easy to back up or inspect with any SQLite tool
- EF Core abstracts schema changes (though SQLite's ALTER TABLE limitations still apply)
- Concurrent writes from multiple threads need caution — EF Core handles connection pooling but SQLite serializes writes
- Not suitable for multi-user scenarios, but this is a local desktop app
