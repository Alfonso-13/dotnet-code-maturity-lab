# ADR 0001: Keep the order flow in one application

Status: accepted for the educational local server, 2026-11-25.

## Context

The portfolio laboratory teaches one order flow across Junior, Middle, and Senior. The local host owns one SQLite database, an open learning endpoint, a separate protected operations read, an optional AI adapter, and an Outbox processor. GitHub Pages runs a labeled browser simulation and has no server, SQLite, or broker.

The current evidence proves idempotent HTTP creation, revision conflicts, and local Outbox recovery. It does not establish a need for independent notification deployment, a distributed message broker, or multiple database owners.

## Decision

Keep one application and one database. Separate responsibilities through the existing `IOrderStore`, `IOrderDeliverySink`, and AI adapter boundaries. Save an order and its Outbox intent in one transaction. Process the Outbox in bounded batches; the default sink records a local SQLite receipt only. Keep the worker opt-in so the laboratory can reproduce and inspect pending work.

## Alternatives considered

| Option | Benefit | Cost now |
| --- | --- | --- |
| Direct synchronous notification call | Smallest number of moving parts | The create request waits on an optional dependency and has a crash gap after saving. |
| Local Outbox in the current application | Durable intent and repeatable failure/recovery exercise | Delayed effect, retry visibility, and one-process worker limits. |
| Separate notification service with a broker | Independent scaling and consumer ownership when justified | Network failure modes, duplicate delivery, broker operations, schema evolution, and cross-service tracing without a demonstrated load or team boundary. |

## Consequences and limits

The local Outbox is not proof of email delivery, RabbitMQ, or exactly-once transport. The current worker has no cross-instance lease; enabling it on multiple replicas could process the same entry concurrently. The unique receipt makes the local sink tolerant to repeats, but a real external sink would need its own idempotency contract. The open order endpoint is intentionally educational and is not a secured production API.

## Revisit when

- Measured load or availability requirements demand independently scaled consumers.
- A second team owns notification policy and its deployment lifecycle.
- A real external sink requires delivery guarantees, dead-letter operations, or a broker.
- A deployment target and operational owner can support tracing, retention, alerts, and recovery across services.

Before a split, capture baseline latency, throughput, failure rates, and recovery time. A new project count alone is not evidence that the split improved the system.
