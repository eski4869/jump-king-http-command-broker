# Jump King HTTP Command Broker Protocol

## Purpose

This protocol defines bidirectional communication between local external tools and Jump King mods through `JumpKingHttpCommandBroker`.

```text
External tool -> command queue -> target mod
External tool <- state snapshot <- target mod
```

The broker routes data but does not know or execute target-specific behavior.

## Target Registration

Each mod registers its logical target name before receiving commands or publishing state.

```csharp
CommandQueueRegistry.Instance.Register("super_saiyan");
```

Examples:

```text
super_saiyan
radio_control
emote
```

An unregistered target cannot receive commands or publish state.

## Command Flow

```mermaid
sequenceDiagram
    participant External as Streamer.bot / Local Tool
    participant Broker as HTTP Broker
    participant Queue as CommandQueueRegistry
    participant Mod as Target Mod

    Mod->>Queue: Register("super_saiyan")
    External->>Broker: GET /command?target=super_saiyan&command=activate&user=alice
    Broker->>Queue: Enqueue("super_saiyan", "alice", "activate")
    Queue-->>Broker: accepted
    Broker-->>External: 202 queued
    Mod->>Queue: TryDequeue("super_saiyan")
    Queue-->>Mod: user="alice", command="activate"
    Mod->>Mod: Execute command on game thread
```

The `202 queued` response means that the command was accepted. It does not mean that execution has finished.

### Command Endpoint

```text
GET http://127.0.0.1:8081/command?target=super_saiyan&command=activate
```

`user` is optional. The broker transports it as an opaque string and does not
interpret identities or permissions.

```text
GET http://127.0.0.1:8081/command?target=radio_control&user=alice&command=jr35
```

Existing consumers can continue to dequeue only the command. Consumers that
need the user value use the three-argument overload.

The broker rejects commands for unregistered targets.

## State Flow

```mermaid
sequenceDiagram
    participant External as Streamer.bot / Local Tool
    participant Broker as HTTP Broker
    participant State as StateSnapshotRegistry
    participant Mod as Target Mod

    Mod->>State: Publish("super_saiyan", json)
    External->>Broker: GET /states?target=super_saiyan
    Broker->>State: TryGet("super_saiyan")
    State-->>Broker: latest JSON snapshot
    Broker-->>External: 200 application/json
```

A state is the latest immutable JSON snapshot for one target. It is not a history or event queue.

The target mod owns:

- the JSON field names
- the meaning of each value
- when a new snapshot is published
- when the snapshot is cleared

The broker stores and returns the JSON without interpreting it.

### Publish State

```csharp
StateSnapshotRegistry.Instance.Publish(
    "super_saiyan",
    "{\"aura_active\":true,\"kamehameha_active\":false}"
);
```

State must be published from the game thread. Publish only when the exposed state changes or at a frequency intentionally chosen by the target mod.

### Read All States

```text
GET http://127.0.0.1:8081/states
```

```json
{
  "super_saiyan": {
    "aura_active": true,
    "kamehameha_active": false
  }
}
```

Only targets with published states are included.

### Read One State

```text
GET http://127.0.0.1:8081/states?target=super_saiyan
```

The response body is the target's JSON object without an additional wrapper.

## Threading Rules

```text
HTTP thread:
  enqueue commands
  read stored state snapshots

Game thread:
  dequeue and execute commands
  create and publish state snapshots
```

The HTTP thread must never call Jump King gameplay code or a target mod state provider.

## Endpoint Summary

| Endpoint | Result |
| --- | --- |
| `GET /command?target=...&command=...&user=...` | Queue one command. `user` is optional. |
| `GET /targets` | Return registered target names as text. |
| `GET /states` | Return all published states as JSON. |
| `GET /states?target=...` | Return one published state as JSON. |

## Lifecycle

```text
BeforeLevelLoad:
  start broker once

ProcessExit:
  stop broker once
```

Command queues and state snapshots live for the Jump King process lifetime.
