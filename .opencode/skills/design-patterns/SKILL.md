---
name: design-patterns
description: Analyze, select, apply, and review software design patterns (GoF, DDD, Architectural) during feature design, refactoring, or architecture evaluation without introducing unnecessary abstractions or overengineering.
---

# Design Patterns

## Objective

Improve software design by selecting and applying patterns that solve **concrete** architectural or implementation problems.

**Core Rule:** Prefer the simplest design that adequately solves the problem. A pattern is only successful if it makes the codebase easier to understand, test, and change. Never introduce a pattern just because it exists.

---

## 1. When to Activate

Use this skill when:
- Designing non-trivial features, modules, or domain models.
- Refactoring growing conditional logic, duplicated workflows, or tightly coupled components.
- Integrating external services, APIs, or legacy systems.
- Managing complex state transitions or object lifecycles.
- Evaluating architectural trade-offs or reviewing code design quality.

**Do NOT activate** for trivial CRUD operations, simple bug fixes, or isolated changes where existing conventions already suffice.

---

## 2. Design Analysis Workflow

Follow these steps before writing or refactoring structural code:

1. **Understand Context & Constraints:** Review business rules, non-functional requirements, existing project conventions, and module boundaries. If **OpenSpec** artifacts exist, treat them as the primary source of functional requirements without inventing extra scope.
2. **Diagnose the Specific Problem:** Pinpoint the exact friction (e.g., exploding `if/switch` branches, tight coupling to a third-party SDK, complex invariant enforcement).
3. **Evaluate Simpler Alternatives First:**
   - Plain functions, modules, or simple constructors.
   - Reusing an existing abstraction in the codebase.
   - Applying an established design pattern (only if simpler options fall short).
4. **Assess Trade-offs:** Weigh coupling reduction, cohesion, and testability against added indirection, file count, and cognitive load.
5. **Implement Idiomatically:**
   - Adapt patterns to the host language's paradigm (e.g., use functions/closures or maps instead of single-method classes for *Strategy* or *Command* in TypeScript/Python when cleaner).
   - Respect dependency direction and existing naming conventions.
   - Do not add speculative extension points or 1:1 interfaces without multiple implementations or a clear boundary need.
6. **Validate:** Ensure existing behavior is preserved, public contracts are testable, and no unnecessary complexity was introduced.

---

## 3. Problem-to-Pattern Quick Matrix

Use this matrix as a diagnostic reference, not a checklist.

### 3.1 Tactical & Behavioral (GoF)
| Design Friction / Problem | Candidate Pattern(s) | Avoid When... |
| :--- | :--- | :--- |
| Complex multi-step construction or many optional params | **Builder** | A standard constructor or options object is clear enough. |
| Decoupling instantiation of interchangeable implementations | **Factory Method / Abstract Factory** | Simple direct instantiation suffices. |
| Incompatible third-party or legacy interfaces | **Adapter** | You control both sides and can align their interfaces directly. |
| Complex subsystem needing a clean, unified entry point | **Facade** | Callers only need 1–2 direct operations. |
| Adding cross-cutting behavior dynamically (logging, retries, caching) | **Decorator / Proxy** | Simple function composition or middleware already handles it. |
| Growing conditional branches for interchangeable algorithms/policies | **Strategy** | There are only 2 simple branches unlikely to grow. |
| Behavior driven by complex lifecycle stages and transition rules | **State** | A simple boolean or status enum with minimal logic is enough. |
| Decoupling event producers from multiple independent reactions | **Observer / Domain Events** | A direct function call is clearer and coupling isn't an issue. |
| Sequential request validation or processing steps | **Chain of Responsibility** | A linear sequence of function calls is easier to trace. |
| Encapsulating actions for queuing, auditing, undo, or deferred run | **Command** | Immediate synchronous execution is all that's needed. |
| Shared algorithm skeleton with customizable steps | **Template Method** | Composition with *Strategy* avoids rigid inheritance hierarchies. |

### 3.2 Domain-Driven Design (DDD)
- **Value Object:** Immutable concepts defined by attributes rather than ID (e.g., `Money`, `Email`, `DateRange`). Use to eliminate primitive obsession.
- **Entity:** Domain objects with a persistent identity across state changes.
- **Aggregate:** Cluster of entities/value objects with a single **Aggregate Root** that enforces transactional invariants. Keep aggregates small.
- **Repository:** Collection-like abstraction for persisting/retrieving Aggregates without leaking database details into the domain.
- **Domain Service:** Stateless business logic that spans multiple aggregates or doesn't naturally belong to one entity.
- **Specification:** Composable, reusable business predicates for validation or querying.

### 3.3 Architectural Patterns
- **Layered / Modular Monolith:** Default choice for clear separation of concerns and strong module boundaries without distributed system overhead.
- **Ports & Adapters (Hexagonal) / Clean Architecture:** Use when core business logic must remain strictly isolated from frameworks, UI, and external I/O.
- **CQRS:** Use *only* when read and write workloads have significantly different scaling, modeling, or performance needs—never for basic CRUD.
- **Event-Driven / Microservices:** Use only when asynchronous decoupling, independent deployment, or team boundaries justify distributed complexity.

---

## 4. Anti-Patterns to Prevent

- **Premature Abstraction & Unnecessary Interfaces:** Do not create `IFoo` for a single `Foo` class unless required for an architectural boundary or test double.
- **Pattern Cargo Cult:** Do not force textbook UML/OOP structures into languages where functions, modules, or structural typing solve the problem natively.
- **Anemic Domain Model:** Keep business rules and invariant checks inside domain entities/value objects rather than scattering them across procedural services.
- **Excessive Layering / Pass-Through Code:** Every layer (Controller → Service → Manager → Repository) must add real value; eliminate layers that merely forward calls.
- **Singleton Abuse:** Prefer explicit dependency injection or module scoping over global mutable singletons.
- **God Objects:** Split classes or modules accumulating unrelated responsibilities.

---

## 5. OpenSpec & Testing Alignment

- **OpenSpec Integration:**
  - *Proposal/Specs:* Identify architectural impact, preserved conventions, and module boundary changes without altering OpenSpec artifacts unless explicitly requested.
  - *Planning:* Document the chosen pattern (or state *"No pattern needed — simple implementation preferred"*) along with alternatives and trade-offs.
  - *Review:* Verify the pattern fulfills the spec without distorting functional requirements.
- **Testing Strategy:**
  - Patterns must **improve** testability. Test public behavior, state transitions, invariants, and shared interface contracts—never private pattern internals.
  - Apply strict test-first practices to critical business rules, financial logic, and complex state machines; keep testing pragmatic for straightforward wiring.

---

## 6. Design Decision Report

Output this concise report **only** when introducing a new pattern that spans multiple files, proposing architectural changes, or explicitly asked for a design review. Skip it for minor implementations.

```markdown
### Design Analysis
- **Problem:** <Concrete design friction being solved>
- **Decision:** <Selected pattern, or "No pattern — direct implementation">
- **Rationale:** <Why this fits the problem and existing architecture>
- **Alternatives Considered:** <Simpler or alternative approaches evaluated>
- **Trade-offs:** <Added complexity, indirection, or maintenance impact>
- **Affected Scope & Testing:** <Modules impacted and how behavior will be verified>
```