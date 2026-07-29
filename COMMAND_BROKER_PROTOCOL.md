# Jump King HTTP Command Broker Protocol

## Boundary

The broker owns:

- loopback HTTP transport
- explicit target registration
- one FIFO queue per target
- immutable parameter copies
- HTTP status responses
- target-owned JSON state providers

The broker does not own:

- command names
- users or player selection
- keys, durations, permissions, or validation
- game behavior
- target-specific parameter schemas

Only `target` is reserved by the transport. Every other query parameter belongs to the target mod.

## Command Contract

```csharp
bool Register(string target);

bool Enqueue(
    string target,
    IReadOnlyDictionary<string, string> parameters
);

bool TryDequeue(
    string target,
    out IReadOnlyDictionary<string, string> parameters
);
```

The parameter dictionary is case-insensitive and immutable. A registered target receives requests in FIFO order. Queues for different targets are independent.

```mermaid
sequenceDiagram
    participant External as External tool
    participant HTTP as HTTP thread
    participant Queue as Target queue
    participant Mod as Target mod / game thread

    Mod->>Queue: Register("radio_control")
    External->>HTTP: GET /command?target=radio_control&user=alice&command=jr35
    HTTP->>Queue: Enqueue(target, parameter copy)
    Queue-->>HTTP: accepted
    HTTP-->>External: 202 queued
    Mod->>Queue: TryDequeue(target)
    Queue-->>Mod: { user: alice, command: jr35 }
    Mod->>Mod: validate, resolve player, start work
```

`202 queued` means accepted by the target queue. It does not mean execution has completed.

## Target Responsibilities

A target mod must:

1. Register its target during initialization.
2. Dequeue only on the game thread.
3. Read and validate its own parameters.
4. Resolve `user` or other routing data through its own optional integrations.
5. Keep multi-frame work in target-owned runtime state.
6. Choose deliberately whether to start one or multiple queued requests per frame.

The common default is one dequeue per frame. Already-running work for separate `PlayerEntity` instances may continue in parallel.

## State Contract

`StateProviderRegistry` maps a target to a target-owned JSON provider. The broker does not store feature state.

```csharp
StateProviderRegistry.Instance.Register(target, GetStateJson);
StateProviderRegistry.Instance.TryGet(target, out json);
```

The target owns the JSON schema. The HTTP thread invokes the provider, so the provider must only serialize thread-safe state and must not access Jump King gameplay APIs.

## Endpoint Summary

| Endpoint | Result |
| --- | --- |
| `GET /command?target=...&...` | Queue one immutable parameter dictionary. |
| `GET /targets` | Return registered target names as text. |
| `GET /states` | Invoke all registered state providers and return JSON. |
| `GET /states?target=...` | Invoke one registered state provider and return JSON. |

## Threading

```text
HTTP thread:
  parse query -> copy parameters -> enqueue
  invoke thread-safe state providers

Game thread:
  dequeue -> validate -> resolve target player -> update target-owned work
  update target-owned runtime state
```

## Lifecycle

```text
BeforeLevelLoad / OnLevelStart:
  Start once

ProcessExit:
  Stop once
```

Command queues and state-provider registrations live for the Jump King process lifetime.
