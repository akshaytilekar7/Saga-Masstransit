# Saga POC: Customer Onboarding with MassTransit

An **orchestration saga** built with a **MassTransit state machine**. A new customer goes through ID verification and sanctions screening before the account is activated or closed. Each step runs in a **separate service**, and the saga coordinates them through messages over RabbitMQ, with its state stored in SQL Server.

> **Part of a set of 4 repos**
> 1. E-Commerce Microservices POC
> 2. Resilience POC
> 3. **Saga POC (MassTransit)** (this repo)
> 4. Auth POC (Keycloak)

---

## Table of contents

- [What this project demonstrates](#what-this-project-demonstrates)
- [The onboarding workflow](#the-onboarding-workflow)
- [Architecture](#architecture)
- [Services](#services)
- [Messages and queues](#messages-and-queues)
- [Repository structure](#repository-structure)
- [Prerequisites](#prerequisites)
- [How to run](#how-to-run)
- [Test scenarios](#test-scenarios)
- [What to look at while it runs](#what-to-look-at-while-it-runs)
- [Design notes](#design-notes)
- [Troubleshooting](#troubleshooting)
- [Known limitations](#known-limitations)

---

## What this project demonstrates

| Topic | What is implemented |
|---|---|
| **Orchestration saga** | A central `OnboardingStateMachine` decides the next step. Services do not know about each other |
| **State machine** | States: `VerifyingId`, `Screening`, `Approved`, `Rejected`, with conditional transitions on the outcome |
| **Persisted saga state** | EF Core repository with **optimistic concurrency** (`RowVersion`) in SQL Server |
| **Transactional outbox** | The saga's state change and its outgoing messages commit together, so a crash cannot leave them out of sync |
| **Commands vs events** | The saga **sends commands** to specific queues and **publishes events** for anyone interested |
| **Failure paths** | Two different rejection paths, each closing the account and publishing `CustomerOnboardingRejected` |
| **Out-of-order messages** | An event that arrives before the saga row is committed faults and is retried (`OnMissingInstance`) |
| **Retry policy** | Immediate-style interval retries (100 ms, 500 ms, 1 s) on every endpoint |
| **Shared contracts** | One `EC.Message` library defines all commands and events |

---

## The onboarding workflow

```mermaid
stateDiagram-v2
    [*] --> VerifyingId: CustomerRegistered<br/>(send VerifyCustomerIdsCommand)

    VerifyingId --> Screening: IdVerificationCompleted = Verified<br/>(send ScreenCustomerCommand)
    VerifyingId --> Rejected: IdVerificationCompleted = Rejected / Inconclusive<br/>(send CloseCustomerAccountCommand,<br/>publish CustomerOnboardingRejected)

    Screening --> Approved: CustomerScreeningCompleted = Clear<br/>(send ActivateCustomerAccountCommand,<br/>publish CustomerOnboardingApproved)
    Screening --> Rejected: CustomerScreeningCompleted = PotentialMatch / ConfirmedHit<br/>(send CloseCustomerAccountCommand,<br/>publish CustomerOnboardingRejected)

    Approved --> [*]
    Rejected --> [*]
```

---

## Architecture

```mermaid
sequenceDiagram
    participant T as Test menu (Participants console)
    participant S as Onboarding Saga
    participant V as Verification handler
    participant SC as Screening Service
    participant C as Customer handler
    participant DB as SQL Server (saga state)

    T->>S: publish CustomerRegistered
    S->>DB: create saga instance (VerifyingId)
    S->>V: send VerifyCustomerIdsCommand
    V-->>S: publish IdVerificationCompleted (Verified)
    S->>DB: state = Screening
    S->>SC: send ScreenCustomerCommand
    SC-->>S: publish CustomerScreeningCompleted (Clear)
    S->>DB: state = Approved
    S->>C: send ActivateCustomerAccountCommand
    S-->>T: publish CustomerOnboardingApproved
```

---

## Services

| Service | Role | Consumes | Produces |
|---|---|---|---|
| **Onboarding** (`EC.OnboardingService`) | The orchestrator. Hosts the state machine and its database | `CustomerRegistered`, `IdVerificationCompleted`, `CustomerScreeningCompleted` | Commands: verify, screen, activate, close. Events: approved, rejected |
| **OnboardingParticipants** (`EC.OnboardingParticipants`) | Does the work for verification and customer account changes. Also contains a **test menu** to start scenarios | `VerifyCustomerIdsCommand`, `ActivateCustomerAccountCommand`, `CloseCustomerAccountCommand` | `IdVerificationCompleted`, and test `CustomerRegistered` events |
| **ScreeningService** (`EC.ScreeningService`) | Simulated sanctions and watch-list screening | `ScreenCustomerCommand` (and `StartScreeningCommand`, used by the case flow in the E-Commerce repo) | `CustomerScreeningCompleted` |

The handlers **simulate** slow external checks with delays (2 s for ID verification, 3 s for screening) and decide the outcome with fake rules (see [Test scenarios](#test-scenarios)).

---

## Messages and queues

| Message | Type | Direction |
|---|---|---|
| `CustomerRegistered` | Event | Test menu publishes, saga consumes (starts the saga) |
| `VerifyCustomerIdsCommand` | Command | Saga sends to queue `EC.VerificationService` |
| `IdVerificationCompleted` (`Verified` / `Rejected` / `Inconclusive`) | Event | Verification publishes, saga consumes |
| `ScreenCustomerCommand` | Command | Saga sends to queue `EC.ScreeningService` |
| `CustomerScreeningCompleted` (`Clear` / `PotentialMatch` / `ConfirmedHit`) | Event | Screening publishes, saga consumes |
| `ActivateCustomerAccountCommand` | Command | Saga sends to queue `EC.CustomerService` |
| `CloseCustomerAccountCommand` | Command | Saga sends to queue `EC.CustomerService` |
| `CustomerOnboardingApproved` / `CustomerOnboardingRejected` | Event | Saga publishes for any subscriber |

**Correlation:** `CorrelationId` equals `CustomerId` and is the saga key for every message.

---

## Repository structure

```
.
├── CoreApplication/
│   └── EC.Message/                 # Shared message contracts (events and commands), copied from the E-Commerce repo
├── Onboarding/EC.OnboardingService/            # Saga host: state machine, EF Core context, migrations
├── OnboardingParticipants/EC.OnboardingParticipants/   # Verification + customer handlers + test menu
├── ScreeningService/EC.ScreeningService/       # Screening handlers
└── docker-compose.yml              # RabbitMQ + SQL Server for local runs
```

> The projects reference `..\..\..\CoreApplication\EC.Message\EC.Message.csproj`, so the `CoreApplication/EC.Message` folder must stay at that relative path. If you move the folders, update the `ProjectReference` in each project.

---

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for RabbitMQ and SQL Server)
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- EF Core tools, version 10: `dotnet tool install --global dotnet-ef --version "10.*"`

---

## How to run

All commands are for **Windows Command Prompt**. (PowerShell: `$env:NAME="value"`; bash: `export NAME=value`.)

### 1. Start RabbitMQ and SQL Server

```
docker compose up -d
docker compose ps
```
Wait until SQL Server is **healthy**. RabbitMQ management UI: http://localhost:15672 (`guest` / `guest`).

### 2. Create the saga database

The saga uses its own database, **`EC_Onboarding_DB`**. The default `appsettings.json` points to `(localdb)`, so override it with the SQL Server container:

```
cd Onboarding\EC.OnboardingService\EC.OnboardingService

set "ConnectionStrings__AppConnectionString=Server=localhost,1433;Database=EC_Onboarding_DB;User Id=sa;Password=YourStrong@Pass123;TrustServerCertificate=True"

dotnet ef database update
```
It creates the saga state table and the MassTransit outbox and inbox tables.

### 3. Start the three services (3 terminals)

Run these in this order. In the **Onboarding** window keep the same `set ...` connection string, or put it in `appsettings.Development.json`.

```
:: Terminal 1: saga
cd Onboarding\EC.OnboardingService\EC.OnboardingService
set "ConnectionStrings__AppConnectionString=Server=localhost,1433;Database=EC_Onboarding_DB;User Id=sa;Password=YourStrong@Pass123;TrustServerCertificate=True"
dotnet run

:: Terminal 2: screening
cd ScreeningService\EC.ScreeningService\EC.ScreeningService
dotnet run

:: Terminal 3: participants + test menu
cd OnboardingParticipants\EC.OnboardingParticipants\EC.OnboardingParticipants
dotnet run
```
RabbitMQ settings default to `localhost`, `guest` / `guest`.

### 4. Start a scenario

In **Terminal 3** an interactive menu appears. Type a number and press Enter:

```
=== Onboarding test menu ===
  1) Happy path                  -> expect Approved
  2) ID rejected                 -> expect Rejected (ID check)
  3) ID inconclusive             -> expect Rejected (ID check, Inconclusive)
  4) Screening potential match   -> expect Rejected (screening)
  5) Screening confirmed hit     -> expect Rejected (screening)
Choose:
```

---

## Test scenarios

The fake handlers decide the outcome from the **first character of the customer id**, so each menu option uses a fixed id.

| Menu | Customer id starts with | ID check | Screening | Final state |
|---|---|---|---|---|
| 1 Happy path | `a...` | Verified | Clear | **Approved** |
| 2 ID rejected | `e...` | Rejected | (skipped) | **Rejected** |
| 3 ID inconclusive | `d...` | Inconclusive | (skipped) | **Rejected** |
| 4 Screening potential match | `b...` | Verified | PotentialMatch | **Rejected** |
| 5 Screening confirmed hit | `f...` | Verified | ConfirmedHit | **Rejected** |

Expected timeline for the happy path: about 2 s for ID verification, then about 3 s for screening, then activation (1 s).

---

## What to look at while it runs

1. **Console logs.** Each service prints one line per step, tagged with the customer id, for example `Registered -> asking Verification to check ID (VerifyingId)`, then `ID verified -> asking Screening ...`, then `Screening clear -> activating account (Approved)`.
2. **The saga row in SQL Server** (`EC_Onboarding_DB`): the saga state table shows one row per customer with `CurrentState`, outcomes, timestamps and the rejection reason.
3. **RabbitMQ UI** (http://localhost:15672):
   - Queues `EC.VerificationService`, `EC.ScreeningService`, `EC.CustomerService` and the saga's own queue.
   - Exchanges for each event type.
4. **Kill a service mid-flow.** Stop **ScreeningService** after choosing scenario 1. The saga stays in `Screening` and the command waits in the queue. Start the service again and the saga finishes. The saga survives restarts because its state is in the database.

---

## Design notes

**Why orchestration (not choreography)?** The whole business process lives in one place, the state machine. You can read the flow, change a step in one file, and always see where each customer is. In choreography the flow is spread across services' event handlers.

**Commands vs events.** The saga **sends** commands to a known queue because it wants one specific service to act (`EndpointConvention` maps each command to its queue). It **publishes** events (approved, rejected) because it does not care who listens.

**Optimistic concurrency.** If two messages for the same customer arrive at the same time, the `RowVersion` check makes one retry instead of overwriting the other.

**Out-of-order delivery.** A fast reply can reach the saga before the saga's own first transaction is committed. `OnMissingInstance(m => m.Fault())` makes that message fault and be retried, instead of being lost.

**Outbox on every endpoint.** The state change and the messages the saga sends commit in one database transaction, so a crash cannot leave the database saying "Screening" while the screening command was never sent.

---

## Troubleshooting

| Problem | Fix |
|---|---|
| Saga cannot connect to the database | The default connection string uses `(localdb)`. Set `ConnectionStrings__AppConnectionString` as shown above in the window that runs the saga |
| `dotnet ef` is not recognized | Install the .NET 10 SDK and `dotnet-ef` 10, reopen the terminal |
| "An Application Control policy has blocked this file" (Windows) | Smart App Control blocks locally built DLLs. Turn it off in Windows Security, or run the migration in a container (see the E-Commerce repo's troubleshooting table) |
| Nothing happens after choosing a scenario | Start the saga and screening service **before** the participants terminal, and check all three connect to RabbitMQ (UI > Connections) |
| Saga stays in `VerifyingId` | The participants service is not running or not listening on `EC.VerificationService` |
| Project does not build: cannot find `EC.Message` | Keep `CoreApplication/EC.Message` at the relative path used by the `ProjectReference` |

---

## Known limitations

- All handlers are **simulations** (fake delays and fake rules). No real ID or sanctions provider is called.
- The test menu in `OnboardingParticipants` is a temporary trigger that replaces a real "customer registered" publisher.
- A rejection simply closes the account. There are no compensating transactions for earlier steps because this flow has none that need undoing.
- Local development setup only: default credentials and plain connections.

---

## Related repositories

- **E-Commerce Microservices POC**: the case flow also sends a `StartScreeningCommand` that `ScreeningService` handles
- **Resilience POC**
- **Auth POC (Keycloak)**
Displaying MS.txt.
