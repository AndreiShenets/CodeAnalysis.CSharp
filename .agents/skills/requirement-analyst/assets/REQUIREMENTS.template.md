# Requirements: {project or (micro)service Name}

> **Status:** Draft  
> **Date:** {date}  
> **Prepared by:** {User Name} with help of `requirement-analyst` skill, using {LLM Model Name and Version}  
> **Audience:** Architects, Technical Leads, Engineering Managers  

---

## 1. Executive Summary

{2–4 sentence summary of what the purpose is, why it exists, and its strategic value.}

---

## 2. Problem Statement

{Describe the problem being solved. Include current pain points, workarounds, and the cost of inaction.}

---

## 3. Goals & Success Criteria

| Goal | Measurable Success Criterion |
|------|------------------------------|
| {goal} | {criterion} |

---

## 4. Stakeholders

| Role | Name / Team | Responsibility |
|------|-------------|----------------|
| Product Owner | | Prioritisation, acceptance |
| End Users | | Primary system users |
| {other} | | |

---

## 5. User Roles & Personas

### {Role Name}
- **Who they are:** {description}
- **Goals:** {what they want to achieve}
- **Key actions:** {what they do in the system}

---

## 6. Functional Requirements

### 6.1 {Feature Area}

| ID | Requirement | Priority | Notes |
|----|-------------|----------|-------|
| FR-001 | {requirement} | Must Have | |
| FR-002 | {requirement} | Should Have | |
| FR-003 | {requirement} | Could Have | |

> Priority uses MoSCoW: Must Have / Should Have / Could Have / Won't Have

### 6.2 {Feature Area}

...

---

## 7. Non-Functional Requirements

| Category | Requirement | Target |
|----------|-------------|--------|
| Performance | Response time (p95) | < 500ms |
| Availability | Uptime | 99.9% |
| Scalability | Concurrent users | {n} |
| Security | Authentication | {method} |
| Compliance | Regulations | {list} |
| Data Retention | Retention period | {duration} |

---

## 8. Data Requirements

### Core Entities

| Entity | Description | Key Attributes |
|--------|-------------|----------------|
| {Entity} | {description} | {attr1}, {attr2} |

### Data Flows

{Describe how data enters, moves through, and leaves the system.}

---

## 9. Integrations

| System | Direction | Protocol | Purpose |
|--------|-----------|----------|---------|
| {system} | Inbound / Outbound | REST / gRPC / MQ | {purpose} |

---

## 10. Technical Constraints

- **Cloud / Hosting:** {requirement, only if it differs from standard}
- **Technology Stack:** {mandated or preferred, only if it differs from standard}
- **Deployment Model:** {only if it differs from standard}
- **Existing Infrastructure:** {components or services to reuse, if any}
- **Budget Constraints:** {if any}

---

## 11. Scope

### In Scope

- {feature}

### Out of Scope

- {feature / deferred to later version}

---

## 12. Milestones & Timeline

| Milestone | Target Date | Description |
|-----------|-------------|-------------|
| M1 | {date} | {description} |

---

## 13. Assumptions

- {assumption}

---

## 14. Open Questions

| # | Question | Owner | Due |
|---|----------|-------|-----|
| 1 | {question} | | |

---

## 15. Risks

| Risk | Likelihood | Impact | Mitigation |
|------|-----------|--------|------------|
| {risk} | High/Med/Low | High/Med/Low | {mitigation} |

---

## Appendix

### Glossary

| Term | Definition |
|------|------------|
| {term} | {definition} |
