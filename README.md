# JumpKingHttpCommandBroker

JumpKingHttpCommandBroker is a local HTTP command broker for Jump King mods.

It listens on `127.0.0.1:8081` and accepts simple command requests from local tools such as Streamer.bot. The HTTP server only receives commands and appends them to target-specific queues. Each mod is responsible for registering its own target and processing commands on the game thread.

## Endpoint

```text
POST http://127.0.0.1:8081/command
```

```json
{
  "target": "super_saiyan",
  "command": "activate"
}
```

For manual testing, `GET` is also accepted.

```text
http://127.0.0.1:8081/command?target=test&command=hello
```

## Responses

| Status | Body | Meaning |
| --- | --- | --- |
| `202` | `queued` | The command was queued. |
| `400` | `bad request` | `target` or `command` is missing. |
| `400` | `unknown target` | The target has not been registered. |
| `404` | `not found` | The path is not `/command`. |

## Usage From Another Mod

```csharp
private const string Target = "super_saiyan";

public void Start()
{
    CommandQueueRegistry.Instance.Register(Target);
}

public void Update()
{
    string command;

    while (CommandQueueRegistry.Instance.TryDequeue(Target, out command))
    {
        if (command == "activate")
        {
            ActivateFromSettings();
        }
    }
}
```

The broker does not know effect duration, activation mode, or mod-specific payloads. Those details stay inside each target mod.

See [Jump King HTTP Command Broker Protocol](COMMAND_BROKER_PROTOCOL.md) for the command delivery protocol.
