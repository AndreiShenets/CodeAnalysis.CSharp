# {Team name} | {Project, Service or Design Name}

> **Status:** Draft  
> **Date:** {date}  
> **Prepared by:** {User Name} with help of `solution-architect` skill, using {LLM Model Name and Version}  
> **Based on:** REQUIREMENTS.md{, other, if any}  
> **Audience:** Engineering lead, developers, DevOps  

## Summary

**This section is a concise TL;DR; summary that DOES NOT contain all details.**
- One or two sentences on the decision and outcome.
- Key risks or trade-offs.

## Background and Context
What problem exists today, why now, and what motivates this design.

### Current Situation
If available, brief description of how the system works today and key pain points.

### Goals and Benefits
Bullet list of business goals, expected outcomes, value and measurable criteria.

### Stakeholders
Bullet list of teams, roles, and decision makers.

### Links
Bullet list with relevant documentation, tickets, and resources.

## Constraints
Bullet list with technical, organizational, time, budget, regulatory constraints.

## Functional Requirements
Desired functional capabilities with IDs (FR-001, FR-002, …) and MoSCoW priority, according to the example:

### FR-001 | Must Have: {Very short requirement summary}
{Details}

### FR-002 | Should Have: {Very short requirement summary}
{Details}

## Assumptions
Assumptions and what happens if they are wrong or fail, with IDs (A-001, A-002, …), details, impact and mitigation if any, according to the example:

### A-001: {Very short assumption summary}
**Details:** {Details}  
**Impact:** {Impact}  
**Mitigation:** {Mitigation}  

### A-002: {Very short assumption summary}
**Details:** {Details}  

## Non-Functional Requirements / Architecture Characteristics
Non-functional requirements with IDs (NFR-001, NFR-002, …) according to the example:

### NFR-001 | {Category}: {Very short requirement summary}
**Details:** {Details}  

### NFR-002 | {Category}: {Very short requirement summary}
**Details:** {Details}  
**Target:** {Target}  
**Measurement:** {Measurement}  

## Architecture Drivers / ASRs
Architecture-significant requirements, with IDs (ASR-001, ASR-002, …) and priority (1 - Critical, 2 - High, 3 - Medium, 4 - Low), according to the example:

### ASR-001 | {Priority}: {Very short driver summary}
**Details:** {Details}  
**Rationale:** {Rationale}  

## Alternatives, Decisions and Trade-off Analysis
Considered and Rejected, rationale, pros and cons, with IDs (ADR-001, ADR-002, …) according to the example:

### ADR-001: Keycloak Realm Strategy
**Context:** {Context and importance of the decision}

**A**: {Description, chosen option}  
**Pros:** {Pros}  
**Cons:** {Cons}

~~B~~: {Description, rejected option}  
**Pros:** {Pros}  
**Cons:** {Cons}

**Decision | {Picked Option}:** {Rationale}

## Architectural Specification

### Overview
High-level description of the architecture.

### Diagrams
- C4 System context
- C4 Container
- Data flow / sequence (as needed)

### Components and Responsibilities
### Storage and Data Models
Data stores, schemas, retention, and lifecycle.
### Interfaces and Contracts
#### Contracts

Audit log event contract example:

**{Contract name}**
{Important contract information if any and not obvious from the contract}

```json
{
    "i": "550e8400-e29b-41d4-a716-446655440000",
    "ap": "TC",
    "o": "PSPXXX:123e4567-e89b-12d3-a456-426614174000",
    "d": "CLM",
    "rt": "contract",
    "r": "987e6543-e21b-12d3-a456-426614174999",
    "t": "20240601123456",
    "rt": "20290601123456",
    "et": "updated",
    "u": "user@example.com",
    "un": "John Doe",
    "g": "987e6543-e21b-12d3-a456-426614174999",
    "vs": [
        {
            "vi": "status",
            "ov": "In Review",
            "v": "Rejected"
        },
        {
            "vi": "reason",
            "v": "I don't like it"
        }
    ]
}
```
- **i** – event id, GUID v7 for sorting by timestamp.
- **ap** – application id, e.g. `TC`, `SupplierPortal`, `I2P`, `CLM` etc.
- **o** – organization id, the ID of the organization the event belongs to.  
  The `PSPXXX:` part can belong to organization id as well: `PSPXXX:OrganizationId`.  
  In this case it is omitted from the application id. Most of the services use this approach.
- **d** – domain, any domain within an app, defined by the app, no predefined list.  
  Should be as short as possible.
- **rt** – resource type, short, unique, and identifiable name within a domain.
- **r** – resource id.
- **t** – timestamp in the format `YYYYMMDDHHMMSS`, always UTC.  
  More precise timestamps are possible.
- **ru** – retain until, timestamp in the format `YYYYMMDDHHMMSS`, always UTC;  
  indicates when the event may/must be deleted according to the retention policy.
- **et** – event type, domain- and resource-specific arbitrary string describing what happened to the resource.  
  Examples:  
  - `c` – created  
  - `u` – updated  
  - `d` – deleted  
  - `pg` – permission granted  
  - `pr` – permission revoked  
  - `du` – document uploaded  
  - `dr` – document removed  
  Strongly recommended to have values as short as possible to reduce audit log result size.
- **u** – user email as a unique user identifier.  
  Empty value for system processes; alternatively, `SYSTEM` can be used.
- **un** – user name at the time of the action, to correctly represent deleted users.  
  Empty for system users.
- **vs** – values array, can be `null` for event types like “object created” if there are no values.
- **vi** – value identifier, describes the resource attribute that changed  
  (e.g., status, attachment, permission).
- **v** – value after the change or new value at creation; can be empty for deletion.  
  v and ov must not both be empty.
- **ov** – old value before the change; can be empty for newly created attributes.  
  v and ov must not both be empty.

```csharp
public sealed class AuditLog
{
    [JsonPropertyName("i")]
    public Guid Id { get; init; } = Guid.CreateVersion7();

    [JsonPropertyName("ap")]
    public required string ApplicationId { get; init; }

    [JsonPropertyName("o")]
    public required string OrganizationId { get; init; }

    [JsonPropertyName("d")]
    public required string Domain { get; init; }

    [JsonPropertyName("rt")]
    public required string ResourceType { get; init; }

    [JsonPropertyName("r")]
    public required string ResourceId { get; init; }

    [JsonPropertyName("t")]
    public required DateTimeOffset Timestamp { get; init; }

    [JsonPropertyName("ru")]
    public required DateTimeOffset RetainUntil { get; init; }

    [JsonPropertyName("et")]
    public required string EventType { get; init; }

    [JsonPropertyName("u")]
    public required string? UserEmail { get; init; }

    [JsonPropertyName("un")]
    public required string? UserName { get; init; }

    [JsonPropertyName("vs")]
    public IReadOnlyList<HistoryEventValue>? Values { get; init; }
}

public sealed class HistoryEventValue 
{
    [JsonPropertyName("vi")]
    public required string? ValueIdentifier { get; init; }

    [JsonPropertyName("v")]
    public string? NewValue { get; init; }

    [JsonPropertyName("ov")]
    public string? OldValue { get; init; }
}
```

**{Contract name}**
{Important contract information if any and not obvious from the contract}

```csharp
public sealed class ProlongAuditLogRetention
{
    public required string ApplicationId { get; init; }
    public required string OrganizationId { get; init; }
    public required string Domain { get; init; }
    public required string ResourceType { get; init; }
    public required string ResourceId { get; init; }
    public required DateTimeOffset RetainUntil { get; init; }
}
```

#### Endpoints

All endpoints require `Authorization: Bearer <keycloak-jwt>` - {additional info, if any}.

All endpoints can response with:
- `401` ("Unauthorized"): Unauthorized — invalid or expired JWT
- `403` ("Forbidden"): Reason text

---

**GET** `/api/user`

Returns basic info about the authenticated partner user

**Responses:**
- `200` ("OK")
```json
{
    "email": "string",
    "firstName": "string",
    "lastName": "string",
    "partnerOrgName": "string"
}
```

---

**GET** `/api/organizations?active=true`

Returns a list of organizations

**Query:**
- `active` (boolean, optional, default=true): Filter organizations by active status

**Responses:**
- `200` ("OK")
```json
{
    "id": "string",
    "name": "string",
    "active": true
}
```

---

**POST** `/api/organizations`

Adds new organization

**Body:**
```json
{
    "name": "string",
    "active": true
}
```

**Responses:**
- `200` ("OK")

---

#### Events
##### Produces
- `AuditLogEvent` - emitted for auditing purposes when user performs an impersonation action
```json
{
    "i": "uuid-v7",
    "ap": "app name",
    "o": "organization id: 'PSPXXX:orgId' format",
    "d": "Partners",
    "rt": "OrgUser",
    "r": "org user id",
    "t": "event timestamp in 20240601123456 format",
    "rt": "retain until timestamp in 20290601123456 format",
    "et": "impersonation",
    "u": "user@example.com",
    "un": "John Doe",
    "vs": [
        {
            "vi": "partnerOrgId",
            "v": "<partner organization id>"
        },
        {
            "vi": "partnerOrgName",
            "v": "<partner organization name>"
        }
    ]
}
```
##### Consumes
- `IRelocateOrg` - supports organization relocation contract
### Security Design
### Testing Strategy
## Implementation and Evolution Plan
## Risks
Risks with IDs (R-001, R-002, …), Likelihood (No, Low, Medium, High) and Impact (No, Low, Medium, High), according to the example:

### R-001 | {Likelihood} | {Impact}: {Very short risk summary}
**Details:** {Details}  
**Mitigation:** {Mitigation}  

## Open Questions
Open questions with IDs (OQ-001, OQ-002, …), according to the example:

### OQ-001 | {Owner} | {Due}: {Very short question summary}
{Question}

## Architecture Decision Records
