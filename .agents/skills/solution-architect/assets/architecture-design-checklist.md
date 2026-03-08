# Architecture Design Checklist

[Source](https://onventis.atlassian.net/wiki/spaces/PO/pages/2320433203/Architecture+Checklist). Adjusted for the skill.

## 1. Understand the problem
* [ ] Clarify business drivers and goals. As result we should understand:
  * Why is the solution needed?
  * What business problems does it solve?
  * What are the expected benefits?
  * Who are the key stakeholders?
* [ ] Identify constraints driven by business: technical, organizational, regulatory, budget, time. As result we should understand:
  * What limitations must the architecture work within?
  * Are there specific technologies that must be used or avoided?
  * What are the budget and timeline constraints?
* [ ] Provide functional requirements

## 2. Identify Non-Functional Requirements & Architecture Characteristics
* [ ] Identify non-functional requirements and Architecture Characteristics. Try to provide exact key indicators how to measure them. Definitely important for us Characteristics:
  * Reliability and disaster recovery
  * Availability
  * Performance
  * Security
  * Observability
  * Scalability
  * Maintainability
  * Costs
* [ ] Identify compliance with security, regulatory, and audit requirements
* [ ] Identify infrastructure and operational requirements

## 3. Make & Validate Assumptions
* [ ] Document architectural assumptions
* [ ] Assess risks if assumptions fail

## 4. Prioritize Requirements
* [ ] Prioritize architecture characteristics with stakeholders. To identify importance and priority ask stakeholders and yourself the question: “What happens if this requirement is not met?”
* [ ] Identify Architecture-Significant Requirements (ASRs).

## Deliverables of the steps 1-4:
* [ ] Documented business context and constraints
* [ ] List of identified assumptions and risks which cannot be validated but took into account
* [ ] Prioritized list of identified functional requirements with their priorities
* [ ] Prioritized list of identified non-functional requirements and architecture characteristics with explicit key indicators to measure them
* [ ] Prioritized list of identified Architecture-Significant Requirements (ASRs)

---

## 5. Prepare architecture alternatives
For each architecture alternative:
* [ ] Put text with with description
* [ ] Create diagrams
  * [ ] a system context diagram: C4 model level 1
  * [ ] a container level diagram: C4 model level 2
  * [ ] data flow diagrams for key processes
  * [ ] sequence diagrams for key interactions
  * [ ] any other relevant diagrams
* [ ] Put external systems, integrations, dependencies, and boundaries to diagrams
* [ ] Add important comments and additional details to diagrams but try not to overwhelm them

## 6. Decision & Trade-off Analysis
* [ ] Evaluate architectural alternatives
* [ ] Document pros, cons, trade-offs and rationale
* [ ] Strikethrough rejected alternatives with an explanation why it was rejected
* [ ] Select the best-fit architecture alternative

## 7. Define Architectural Specification
* [ ] Produce an informal architecture specification as a separate section
  * [ ] Include result requirements, constraints, assumptions, diagrams
  * [ ] Explicitly define contracts with external systems, and internal components if applicable
  * [ ] Explicitly define communication methods with external systems and internal components if applicable
  * [ ] Add important implementation hints, ideas and guidelines:
    * Technologies
    * Frameworks
    * Data models
    * Storage type
    * Authentication / Authorization ways
    * Patterns
    * Best practices
    * etc
* [ ] Add links to important internal and external documents, articles, etc

## 8. Plan for Implementation & Evolution
* [ ] Define integration strategy with existing systems
* [ ] Outline monitoring and operational processes
* [ ] Propose phased or iterative implementation
* [ ] Design for long-term scalability and extensibility

## 9. Validate the Architecture
* [ ] As the result page tend to be very long, provide very concise TL;DR; summary at the beginning of the page with key points. Don’t forget to put a warning like “**This section is a concise TL;DR; summary that DOES NOT contain all details.**”
* [ ] Discuss and validate architecture with stakeholders, Architecture Board and target team
* [ ] Do adjustments based on feedback

## Deliverables of the steps 5-9:
* [ ] An informal architecture specification
* [ ] Implementation and evolution plan
* [ ] Summary at the top of an architecture document
