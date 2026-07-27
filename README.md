# JumpKingHttpCommandBroker

JumpKingHttpCommandBroker is a local HTTP command and state broker for Jump King mods.

It listens on `127.0.0.1:8081`. External tools such as Streamer.bot can send commands to registered mod targets and read the latest JSON state published by those mods.

The HTTP server never executes game-specific behavior. Commands are queued for mods to consume on the game thread, and states are immutable snapshots previously published from the game thread.

## Endpoints

| Endpoint | Description |
| --- | --- |
| `GET /command?target=...&command=...&user=...` | Queue a command for a registered target. `user` is optional. |
| `GET /targets` | List registered targets. |
| `GET /states` | Return all published states as JSON. |
| `GET /states?target=...` | Return the latest state for one target. |

All responses include `Cache-Control: no-store`.

### Send a Command

```text
http://127.0.0.1:8081/command?target=super_saiyan&command=activate
```

The optional `user` value is delivered without interpretation:

```text
http://127.0.0.1:8081/command?target=radio_control&user=alice&command=jr35
```

### Read All States

```text
http://127.0.0.1:8081/states
```

```json
{
  "radio_control": {
    "enabled": true,
    "debug": false
  },
  "super_saiyan": {
    "aura_active": true,
    "kamehameha_active": false
  }
}
```

### Read One State

```text
http://127.0.0.1:8081/states?target=super_saiyan
```

```json
{
  "aura_active": true,
  "kamehameha_active": false
}
```

## Responses

| Status | Body | Meaning |
| --- | --- | --- |
| `200` | text or JSON | Targets or state returned. |
| `202` | `queued` | Command queued. |
| `204` | empty | Target registered but no state published. |
| `400` | `bad request` | Required parameter missing or empty. |
| `400` | `unknown target` | Command target not registered. |
| `404` | `unknown target` | State target not registered. |
| `404` | `not found` | Unsupported path. |
| `405` | `method not allowed` | Request method is not `GET`. |

## Usage From Another Mod

Register the target before receiving commands or publishing state.

```csharp
private const string Target = "super_saiyan";

public void Start()
{
    CommandQueueRegistry.Instance.Register(Target);
}
```

Consume commands on the game thread.

```csharp
public void Update()
{
    string command;

    if (CommandQueueRegistry.Instance.TryDequeue(Target, out command))
    {
        StartCommand(command);
    }
}
```

Targets that need the optional user value can use the compatible overload:

```csharp
string user;
string command;

if (CommandQueueRegistry.Instance.TryDequeue(Target, out user, out command))
{
    RouteCommand(user, command);
}
```

Publish a valid JSON snapshot from the game thread whenever the exposed state changes.

```csharp
StateSnapshotRegistry.Instance.Publish(
    Target,
    "{\"aura_active\":true,\"kamehameha_active\":false}"
);
```

Clear a state that should no longer be exposed.

```csharp
StateSnapshotRegistry.Instance.Clear(Target);
```

The broker does not interpret state fields or command strings. Their meaning remains owned by the target mod.

See [Jump King HTTP Command Broker Protocol](COMMAND_BROKER_PROTOCOL.md) for the complete protocol.
