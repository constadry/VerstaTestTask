# Instructions for implementation agents

This repository is currently a specification-first handoff. At the start of every new implementation or verification session, read this AGENTS.md first, then README.md, docs/SPEC.md, docs/UI-BRIEF.md, and docs/TDD-PROTOCOL.md completely before adding source code. Do not rely only on a previous transcript summary.

## Product and architecture constraints

- Build the delivery-order application described in docs/SPEC.md; do not add unrelated logistics features.
- Use ASP.NET Core 9, EF Core, PostgreSQL, and ordinary React.JS with TypeScript and Vite. ASP.NET 9 is pinned only to meet the source assignment; do not change its target version without explicit approval.
- Do **not** substitute ReactJS.NET / React.NET. The task says React.JS; the old server-side library is an explicitly rejected option.
- Keep one Git repository, one .NET solution, one production web deployment, and one ASP.NET Core application project. A separate test project is allowed.
- Put React source under the web project as ClientApp. In production, build it into static files served by the same ASP.NET Core container.
- Keep a modular monolith. Do not manufacture API/UI repositories, BFFs, or extra microservices.
- On Windows, run Docker Compose based integration, smoke, PostgreSQL and Kafka verification from WSL, not from a PowerShell Docker daemon assumption.
- Any test that depends on Docker Compose services must start compose, run the test commands, collect evidence and tear compose down inside one WSL shell invocation/script. Do not start containers in one shell and run tests in another; for this project, treat those containers as unavailable outside that same shell session.
- Kafka is required only for the small OrderCreatedV1 outbox flow. Do not create a dummy consumer service just to claim Kafka usage.

## Required implementation order

1. Create only the non-behavioural scaffold: solution, web/test projects, React app, .gitignore, .dockerignore, test runner, and basic quality configuration.
2. Have the independent Test Author create a contract test for the first vertical slice and demonstrate a meaningful red failure.
3. Implement the smallest amount of production code to make that exact test green; refactor only after the relevant suite remains green.
4. Repeat test-first vertical slices for orders, UI, outbox/Kafka, and Docker integration.
5. Run the independent Reviewer gate, mutation checks, CI workflow, and replace every planned README instruction with a verified one.

## Mandatory test-first protocol

- Follow docs/TDD-PROTOCOL.md. Red -> Green -> Refactor is mandatory for every observable behaviour.
- An implementer may add focused unit tests before its own small design step, but independent Contract tests are the non-negotiable delivery gate.
- If you are the implementation agent, do not edit accepted files under tests/DeliveryOrders.Tests/Contract, tests/DeliveryOrders.Tests/Integration, tests/DeliveryOrders.Tests/Support or ClientApp acceptance-test files. Submit a Test Change Request instead.
- A red test must compile, run, and fail because the expected behaviour is absent or incorrect. A build error, skipped test, or failed fixture is not a valid red state.
- Do not create production behaviour before the corresponding red test exists, except the minimal non-behavioural test scaffold.
- Do not weaken assertions, delete a boundary case, mock the system under test, or lower a quality threshold to obtain green.
- Before completion, an independent reviewer must validate requirement-to-test traceability and review surviving mutations in the designated critical modules.

## Engineering rules

- All external configuration must come from appsettings plus environment variables. Commit only safe examples; never commit secrets.
- Keep money/weight/date handling deterministic: decimal for weight, DateOnly for pickup date, UTC for timestamps.
- Persist an order and its outbox record in one database transaction. Mark outbox messages processed only after Kafka acknowledges delivery.
- Use database uniqueness for the public order number; do not rely on an in-memory counter.
- Return RFC 7807 ProblemDetails for API failures and display field errors next to the relevant UI control.
- Keep the user UI in Russian and technical logs/event names in English.
- Keep the UI warm, modern and light-only, with only a subtle Versta-inspired blue-graphite accent; do not add a logo, search, filters, user-controlled sorting or a dark-theme toggle.
- Seed exactly three valid demo Orders, ORD-DEMO-001 through ORD-DEMO-003, only when ASPNETCORE_ENVIRONMENT=Demo and Seed__DemoOrders=true. Compute future pickup dates from the injected TimeProvider in Europe/Moscow. The seed must be idempotent, must not create OutboxMessages/Kafka events, and must be disabled in Production and tests.
- Run formatting, build, tests, Docker build, compose configuration validation, and the manual smoke scenario before calling the task complete.
- For Docker-backed evidence, record the exact single WSL command or script path that performed docker compose up, the checks/tests, and docker compose down in one run.
- Keep the evidence for every red/green/review gate in the task transcript or CI logs, including exact command, test name, and result.

## Do not

- Do not use SQLite in the Docker/demo path; PostgreSQL is the intended persistence engine.
- Do not use floating point for cargo weight.
- Do not use Kafka as a synchronous dependency of the create-order request.
- Do not hide a Kafka failure by pretending an event was delivered.
- Do not expose addresses in the Kafka event unless a real downstream requirement is added.
- Do not introduce authentication, edit/delete, maps, payments, or delivery-status workflow without an explicit scope change.
- Do not have the same agent silently author, weaken, and approve an acceptance test for its own implementation.

If a material requirement is ambiguous, preserve the stated default in docs/SPEC.md and record the assumption in README rather than silently inventing a broad new feature.
