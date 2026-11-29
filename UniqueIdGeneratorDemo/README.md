# Snowflake ID Generator (C#)

A lightweight, thread-safe, zero-dependency C# implementation of a Twitter Snowflake-like distributed unique ID generator.

## Key Features

* **64-bit numeric IDs (`long` / `Int64`):** Fits in a C# long (Int64), keeping IDs compact and fast for indexing while requiring string serialization in JSON when consumed by JavaScript clients..
* **Roughly time-ordered / date-sortable:** Placing the 41-bit millisecond timestamp in the most significant bits makes newer IDs generally larger than older ones, supporting chronological ordering and range queries. (`ORDER BY Id ASC` sorts records chronologically without requiring a separate timestamp index).
* **Decentralized & High-Throughput:** Designed for in-process generation with zero network hops or central database locks. Supports up to **1,024 independent nodes** (`0–1023`), each generating up to **4,096 unique IDs per millisecond** (`0–4095`).
* **Thread-Safe with Rollover Handling:** UUses synchronization and sequence rollover handling within a millisecond, while guarding against backward clock jumps and node ID collisions in distributed environments.
* **Decodable Metadata:** Includes a `Decode(long id)` helper to unpack the exact UTC creation timestamp, `NodeId`, and sequence number from any generated ID.


## 64-Bit ID Structure

### Bit Layout Diagram

```text
 63   62                                        22  21        12  11          0
+----+-------------------------------------------+-------------+-------------+
| 0  |        Timestamp (41 bits)                | Node (10b)  | Seq (12b)   |
+----+-------------------------------------------+-------------+-------------+
 Sign   Milliseconds since custom epoch           0 - 1023      0 - 4095
(1b)    (~69 years lifespan, k-sortable)          (Worker/Pod)  (Per ms/node)
```

### Bit Breakdown

| Bit Range | Width | Field | Description |
| :--- | :--- | :--- | :--- |
| `63` | 1 bit | **Sign Bit** | Always `0` so all generated IDs are positive numbers. |
| `62 – 22` | 41 bits | **Timestamp** | Milliseconds elapsed since the custom epoch (~69 years lifespan). |
| `21 – 12` | 10 bits | **Node ID** | Unique worker/pod/instance identifier (`0` to `1023`). |
| `11 – 0` | 12 bits | **Sequence** | Per-millisecond counter (`0` to `4095`) for IDs generated within the same ms. |

Because the timestamp sits in the highest-order bits (`62–22`), comparing two IDs numerically directly compares their creation times.

## Architecture: Local Generation vs. Dedicated ID Service

In most distributed systems, **there is no single central ID service called on every request**. Instead:

* **In-Process / Local Generator per Service Instance (Recommended Default):** Each running service instance, pod, or worker embeds its own `SnowflakeIdGenerator` in memory with a unique `NodeId` (`0–1023`). Generating an ID requires zero network calls, has ultra-low latency, and avoids a single point of failure. Coordination only happens at startup to assign non-overlapping `NodeId`s.
* **Dedicated / Shared ID Service (Optional):** You can optionally run a standalone ID generator service (or a small pool of instances, each holding a `NodeId`) that other services call over HTTP/gRPC—useful for short-lived/serverless workers or polyglot environments where centralizing clock/config management is desired, at the cost of a network hop and service dependency.

## Quick Start

### Basic Usage

```csharp
// Initialize once per application instance with a unique NodeId (0–1023)
var generator = new SnowflakeIdGenerator(nodeId: 1);

// Generate a numerical, time-sortable ID
long id = generator.NextId();

// Decode metadata back out of the ID
var (timestampUtc, nodeId, sequence) = generator.Decode(id);

Console.WriteLine($"ID:        {id}");
Console.WriteLine($"Created:   {timestampUtc:O}");
Console.WriteLine($"Node ID:   {nodeId}");
Console.WriteLine($"Sequence:  {sequence}");
```

### ASP.NET Core Dependency Injection

Register `SnowflakeIdGenerator` as a **singleton** per running instance and provide a distinct `NodeId` via configuration or environment variables:

```csharp
builder.Services
    .AddOptions<SnowflakeOptions>()
    .BindConfiguration("Snowflake")
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton(sp =>
{
    var options = sp.GetRequiredService<IOptions<SnowflakeOptions>>().Value;
    return new SnowflakeIdGenerator(options.NodeId, options.EpochMs);
});
```

Configure each instance via environment variables:

```env
Snowflake__NodeId=1
```
