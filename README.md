# JumpKingHttpCommandBroker

JumpKingHttpCommandBroker is a local HTTP command and state broker for Jump King mods.

It listens on `127.0.0.1:8081`. External tools such as Streamer.bot send requests to registered targets. The broker interprets only `target`; every other query parameter is copied into an immutable dictionary and queued unchanged for the target mod.

The HTTP thread never calls Jump King gameplay code. Target mods dequeue requests and execute them on the game thread.

## Endpoints

| Endpoint | Description |
| --- | --- |
| `GET /command?target=...&...` | Queue parameters for a registered target. At least one non-`target` parameter is required. |
| `GET /targets` | List registered targets. |
| `GET /states` | Invoke every registered state provider and return the results as JSON. |
| `GET /states?target=...` | Invoke one registered state provider and return its JSON. |

All responses include `Cache-Control: no-store`.

## Commands

```text
http://127.0.0.1:8081/command?target=super_saiyan&command=activate
http://127.0.0.1:8081/command?target=radio_control&user=alice&command=jr35
http://127.0.0.1:8081/command?target=keyed_save_states&command=save&key=slot-a&user=alice
```

`command`, `user`, and `key` are examples of target-owned parameters. They are not defined or validated by the broker.

## Responses

| Status | Body | Meaning |
| --- | --- | --- |
| `200` | text or JSON | Targets or state returned. |
| `202` | `queued` | Request accepted by the target queue. |
| `204` | empty | State provider returned no state. |
| `400` | `bad request` | `target` or all target-owned parameters are missing. |
| `400` | `unknown target` | Command target not registered. |
| `404` | `unknown target` | State target not registered. |
| `404` | `not found` | Unsupported path. |
| `405` | `method not allowed` | Request method is not `GET`. |

## Usage From Another Mod

Register one target during initialization:

```csharp
private const string Target = "super_saiyan";

CommandQueueRegistry.Instance.Register(Target);
```

Consume at most the amount of work the target mod deliberately accepts during one game frame:

```csharp
IReadOnlyDictionary<string, string> parameters;

if (CommandQueueRegistry.Instance.TryDequeue(Target, out parameters))
{
    string command;
    if (parameters.TryGetValue("command", out command))
    {
        StartCommand(command);
    }
}
```

The queued dictionary is a case-insensitive immutable copy. Mutating the original input after `Enqueue` cannot change queued work.

State is produced by the target mod when requested:

```csharp
StateProviderRegistry.Instance.Register(
    Target,
    delegate { return "{\"aura_active\":true}"; }
);
```

The provider runs on the HTTP thread. It must only serialize thread-safe,
target-owned state and must not call Jump King gameplay APIs.

See [Jump King HTTP Command Broker Protocol](COMMAND_BROKER_PROTOCOL.md) for the complete contract.
