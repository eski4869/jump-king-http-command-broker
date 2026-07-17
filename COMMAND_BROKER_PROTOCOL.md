# Jump King HTTP Command Broker Protocol

## Purpose

This protocol defines how external tools and Jump King mods communicate through `JumpKingHttpCommandBroker`.

The broker receives local HTTP commands and routes them to registered mod targets. The broker does not know or execute any game-specific behavior.

## Overview

An external tool, such as Streamer.bot, sends an HTTP request to the broker.

The broker reads:

- `target`
- `command`

Then the broker enqueues the command into the queue registered for that target.

Each mod registers its own target name and consumes commands from its queue during its own update loop.

## Sequence

```mermaid
sequenceDiagram
    participant External as Streamer.bot / Local Tool
    participant Broker as JumpKingHttpCommandBroker
    participant Registry as CommandQueueRegistry
    participant Mod as Target Mod

    Mod->>Registry: Register("super_saiyan")
    External->>Broker: GET /command?target=super_saiyan&command=activate
    Broker->>Registry: Enqueue("super_saiyan", "activate")
    Registry-->>Broker: accepted
    Broker-->>External: 202 queued
    Mod->>Registry: TryDequeue("super_saiyan")
    Registry-->>Mod: "activate"
    Mod->>Mod: Execute activate
```

## Target Registration

A target mod must register its target name before it can receive commands.

```csharp
CommandQueueRegistry.Instance.Register("super_saiyan");
```

The target name is the logical address of the mod.

Examples:

```text
super_saiyan
screen_shake
low_gravity
```

## Command Delivery

The broker only accepts commands for registered targets.

If a request is sent to an unknown target, the broker returns:

```text
HTTP 400 unknown target
```

This prevents typo commands or commands for unloaded mods from being silently accepted.

## HTTP API

### GET

```text
GET http://127.0.0.1:8081/command?target=super_saiyan&command=activate
```

### POST

```text
POST http://127.0.0.1:8081/command
Content-Type: application/json

{
  "target": "super_saiyan",
  "command": "activate"
}
```

## Responses

| Status | Body | Meaning |
| --- | --- | --- |
| `202` | `queued` | The command was accepted and queued. |
| `400` | `bad request` | The request did not contain a valid target or command. |
| `400` | `unknown target` | The target has not been registered by any loaded mod. |
| `404` | `not found` | The path is not supported. |

## Target Mod Responsibilities

A target mod is responsible for:

- registering its target name
- polling its queue from the game thread
- interpreting command strings
- executing game behavior
- reading its own settings

The broker must not know target-specific behavior.

For the general case, a target mod should dequeue one command only when it is ready to start a new command.

```csharp
private string _currentCommand;

public void Update()
{
    if (_currentCommand == null &&
        CommandQueueRegistry.Instance.TryDequeue("super_saiyan", out string command))
    {
        _currentCommand = command;
        StartCommand(command);
    }

    if (_currentCommand != null)
    {
        UpdateCurrentCommandOneFrame();

        if (IsCurrentCommandFinished())
        {
            _currentCommand = null;
        }
    }
}
```

This keeps long-running commands, such as frame-based input macros, from starting multiple queued commands in the same frame.

A mod may drain multiple commands in one frame only when each command is a small immediate trigger and the mod explicitly wants that behavior.

## Broker Responsibilities

The broker is responsible for:

- starting one local HTTP server
- accepting requests from `127.0.0.1`
- parsing `target` and `command`
- rejecting unknown targets
- enqueueing commands
- stopping the HTTP server when Jump King exits

The broker must not:

- call Jump King gameplay code from the HTTP thread
- know command-specific behavior
- know target mod settings
- create target queues implicitly
- execute commands directly

## Threading Rule

HTTP requests are handled on the broker thread.

Game behavior must run on the Jump King game thread.

```text
HTTP thread:
  enqueue only

Game thread:
  dequeue and execute
```

## Lifecycle

```text
BeforeLevelLoad / OnLevelStart:
  start broker once

ProcessExit:
  stop broker once
```

## Current Targets

The current Super Saiyan integration uses the target:

```text
super_saiyan
```

Supported commands:

```text
activate
kamehameha
deactivate
```