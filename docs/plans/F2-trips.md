# F2 — Trips: implementation plan

_Status: Approved · Last updated: 2026-12-03 · Spec: docs/specs/features/F2-trips.md (Approved 2026-11-24) · Standards: docs/rules/, CLAUDE.md_

## Validation record
| Check | Result |
|---|---|
| V1 Spec file exists | Pass |
| V2 Spec status is Approved | Pass (status found: Approved) |
| V3 Open questions section has no unchecked items | Pass (none) |
| V4 Every acceptance criterion is complete and appears in the test plan | Pass (F2.AC1 to F2.AC13; each has Given, when, then) |
| V5 No placeholders left in the spec | Pass (the delete dialog body uses `{name}`, a runtime value, not a placeholder) |

## Context
Users create named trips, see their own trips newest first, and delete a trip after confirming. Deleting removes everything in it. Trips are the container for F3 to F6, so this feature also defines the cascade those features rely on (F2.R6). Depends on F1 for the session guard and ownership helper (F1.R10, F1.R11), both now built and wired (F1 committed as 01eb35f). Build step 2.

This plan was re-run after F1 was built. The earlier F2 plan planned a new `TripAccessFilter` for session and ownership checks. F1 already provides both, so F2.T7 now reuses them instead.

## Standards check
| Source | Rule | How this plan complies, or the conflict |
|---|---|---|
| docs/rules/project-rules.md | Unit tests only | Complies. The owner filter in the list query and the cascade delete are code review, as the rules allow. |
| docs/rules/project-rules.md | Test names carry the AC ID | Complies. `F2_AC1_...` method names with `// F2.AC1` comments; `it("F2.AC1 ...")` in Vitest. |
| docs/rules/project-rules.md | Multi-record writes in one transaction | Complies. Delete removes the trip and its people, expenses, shares and payments in one transaction (F2.R6). |
| docs/rules/project-rules.md | Times stored in UTC | Complies. `CreatedAt` is UTC. |
| docs/rules/project-rules.md | Logger only | Complies. |
| docs/rules/project-rules.md | Parameterised queries only | Complies. EF Core LINQ with parameters; no string-built SQL. |
| CLAUDE.md | Vertical slice, feature folders | Complies. `server/Features/Trips/CreateTrip`, `ListTrips`, `DeleteTrip`, `TripDeletion`. |
| CLAUDE.md | MediatR, FluentValidation, EF Core directly | Complies. |
| CLAUDE.md | Audit fields on major entities | Complies with the 2026-11-24 decision: `Trips` gets CreatedAt, CreatedBy, UpdatedAt, UpdatedBy. `CreatedBy` and `UpdatedBy` are text (nvarchar(320)) holding the user's Id, the same as F1 (F1 decision 2026-11-25). `UpdatedAt` and `UpdatedBy` stay null, because a trip is never edited. |
| CLAUDE.md | Reuse existing shared code before adding new code | Complies. F2 reuses the F1 session guard, ownership helper, `SessionTokenHash` and `IClock`. |
| CLAUDE.md | Strict TypeScript; TanStack Query; React Hook Form with Zod | Complies. |
| CLAUDE.md | 80% coverage on business logic, handlers, validators | Planned. |

## Approach
- Trip name rules live in one validator (F2.T2). Only create uses it, because rename is not in MVP.
- Every trip endpoint is protected by F1's `SessionGuardFilter` (401 without a session, handler not called). Nothing new is written for the session check.
- Ownership uses F1's `TripOwnershipHelper.IsOwnedBy(ownerId, currentUserId)`. A missing trip and another user's trip both return not-found (F2.R7, F1.R11). The list query also filters by the owner in the database (F2.R4).
- Delete runs in one transaction. The cascade removes rows that F3 to F6 own, through a single `TripDeletion` service that those features register with, so the cascade lives in one place.
- Create returns the new trip, and the frontend opens the trip page straight away (F2.R5).
- Client: the trip screens call their API through the F1 pattern (Axios client, React Hook Form with Zod, TanStack Query). A 401 from any trip request uses the F1 `useRedirectOnUnauthorized()` hook, so the visitor goes to Log in and back. The F1 `/trips` placeholder is replaced by the real list.

## Data model, endpoints and technical choices
Data model:
- `Trips`: Id, Name (1 to 100 characters, trimmed), OwnerUserId (foreign key to `Users.Id`, restricted on delete, so a user with trips cannot be removed silently), CreatedAt, CreatedBy (nvarchar(320)), UpdatedAt (null), UpdatedBy (nvarchar(320), null). Only these fields; no others (F2.R8, F2.AC13).

Endpoints (all require the F1 session guard):
- `GET /api/trips` (list the user's trips, newest first)
- `POST /api/trips` (create)
- `GET /api/trips/{tripId}` (open one trip; a trip that is not the user's returns 404)
- `DELETE /api/trips/{tripId}` (delete after the client confirms; a trip that is not the user's returns 404)

| Choice | Status | Source |
|---|---|---|
| EF Core, MediatR, FluentValidation | Decided | CLAUDE.md |
| F1 `SessionGuardFilter` and `TripOwnershipHelper` reused | Decided | F1 build (committed 01eb35f) |
| Delete in one transaction | Decided | Project rules (multi-record writes) |
| `TripDeletion` service for the cascade | Proposed | Keeps the cascade in one place |
| `OwnerUserId` foreign key restricted on delete | Proposed | Data integrity; no user deletion exists in MVP |

## Files
| Path | Create / change | Purpose |
|---|---|---|
| server/Features/Trips/CreateTrip/ | Create | Command, validator (name rules), handler, endpoint, response, tests |
| server/Features/Trips/ListTrips/ | Create | Query, handler (owner filter in the query, newest first), endpoint, response, tests |
| server/Features/Trips/DeleteTrip/ | Create | Command, handler (ownership, transaction, cascade), endpoint, tests |
| server/Features/Trips/TripDeletion/ | Create | Service that deletes a trip's child data in one transaction |
| server/Features/Trips/TripEndpoints.cs | Create | Maps the four trip endpoints with `SessionGuardFilter` attached |
| server/Common/Auth/SessionGuardFilter.cs | Reuse (F1) | 401 without a session |
| server/Common/Auth/TripOwnershipHelper.cs | Reuse (F1) | Not-found for another user's or a missing trip |
| server/Persistence/ | Change | Trip entity, configuration, AppDbContext registration, migration |
| server/Program.cs | Change | Register `TripDeletion` and map the trip endpoints |
| client/src/features/trips/ | Create | TripList, NewTripForm, DeleteTripDialog, api, Zod schemas |
| client/src/routes/AppRoutes.tsx | Change | Replace the `/trips` placeholder with the list, add `/trips/:tripId` and `/trips/new` |
| client/src/tests/trips/ | Create | Vitest and React Testing Library tests |

## Tasks
| Task | Title | Files | ACs covered | Done when |
|---|---|---|---|---|
| F2.T1 | Trip entity configuration and migration | server/Persistence/Entities/Trip.cs, server/Persistence/Configurations/TripConfiguration.cs, server/Persistence/AppDbContext.cs, server/Persistence/Migrations/<timestamp>_AddTrips.cs | F2.AC13 (storage) | Migration applies to an empty database. Needs approval (migration). |
| F2.T2 | Trip name validator | server/Features/Trips/CreateTrip/CreateTripValidator.cs, tests/Application.Tests/Trips/CreateTripValidatorTests.cs | F2.AC2, F2.AC3 | `dotnet test --filter "FullyQualifiedName~F2_AC2|F2_AC3"` passes. |
| F2.T3 | Create trip use case | server/Features/Trips/CreateTrip/CreateTripCommand.cs, server/Features/Trips/CreateTrip/CreateTripHandler.cs, server/Features/Trips/CreateTrip/CreateTripEndpoint.cs, server/Features/Trips/CreateTrip/CreateTripResponse.cs, tests/Application.Tests/Trips/CreateTripHandlerTests.cs | F2.AC1, F2.AC4, F2.AC13 | Create tests pass on EF Core InMemory. |
| F2.T4 | List trips use case | server/Features/Trips/ListTrips/ListTripsQuery.cs, server/Features/Trips/ListTrips/ListTripsHandler.cs, server/Features/Trips/ListTrips/ListTripsEndpoint.cs, server/Features/Trips/ListTrips/ListTripsResponse.cs, tests/Application.Tests/Trips/ListTripsHandlerTests.cs | F2.AC5, F2.AC6, F2.AC11 | List tests pass (owner filter, order, empty). |
| F2.T5 | Delete trip use case | server/Features/Trips/DeleteTrip/DeleteTripCommand.cs, server/Features/Trips/DeleteTrip/DeleteTripHandler.cs, server/Features/Trips/DeleteTrip/DeleteTripEndpoint.cs, tests/Application.Tests/Trips/DeleteTripHandlerTests.cs | F2.AC7, F2.AC12 | Delete tests pass with mocked services. |
| F2.T6 | Cascade service | server/Features/Trips/TripDeletion/TripDeletionService.cs, server/Features/Trips/TripDeletion/ITripDeletionService.cs, tests/Application.Tests/Trips/TripDeletionServiceTests.cs | F2.AC7 | Cascade calls are tested; the database cascade is in code review. |
| F2.T7 | Protect trip endpoints with F1 guard and ownership | server/Features/Trips/TripEndpoints.cs, server/Program.cs, tests/Application.Tests/Trips/TripAccessTests.cs | F2.AC9, F2.AC10 | Tests pass: another user's trip gives not-found through `TripOwnershipHelper`, and no session gives 401 without calling the handler. Needs approval (authentication wiring). |
| F2.T8 | Trip list, new trip form, trip page and delete dialog | client/src/features/trips/components/TripList.tsx, client/src/features/trips/components/NewTripForm.tsx, client/src/features/trips/components/DeleteTripDialog.tsx, client/src/features/trips/api/tripsApi.ts, client/src/features/trips/schemas/tripSchemas.ts, client/src/routes/AppRoutes.tsx, client/src/tests/trips/TripScreens.test.tsx | F2.AC1, F2.AC2, F2.AC3, F2.AC8, F2.AC11, F2.AC13 | `npm run test -- --run`, `npm run lint` and `npm run build` pass, with the component tests named by AC ID. |
| F2.T7a | Open one trip (gap closed after F2.T8) | server/Features/Trips/GetTrip/GetTripQuery.cs, server/Features/Trips/GetTrip/GetTripHandler.cs, server/Features/Trips/GetTrip/GetTripResponse.cs, server/Features/Trips/TripEndpoints.cs, server/Features/Trips/GetTrip/GetTripEndpoint.cs, tests/Application.Tests/Trips/GetTripHandlerTests.cs, client/src/features/trips/api/tripsApi.ts, client/src/features/trips/components/TripPage.tsx, client/src/routes/AppRoutes.tsx, client/src/tests/trips/TripPage.test.tsx | F2.AC9 (opens), F2.AC1 (page shows the trip) | `dotnet test --filter "FullyQualifiedName~F2_AC9|FullyQualifiedName~F2_AC12"` passes; `npm run test -- --run`, lint and build pass. |

## Test plan
| AC | Unit test | Or code review (reason) |
|---|---|---|
| F2.AC1 | F2.AC1 create returns the new trip owned by the requester (handler, mocked repo) | |
| F2.AC2 | F2.AC2 rejects a name of only spaces (validator) | |
| F2.AC3 | F2.AC3 rejects 101 characters and accepts 100 (validator) | |
| F2.AC4 | F2.AC4 saves two trips with the same name (handler, mocked repo) | |
| F2.AC5 | F2.AC5 list returns only the requester's trips (handler, mocked repo) | Database: the owner filter is in the query itself |
| F2.AC6 | F2.AC6 list is newest first (handler, mocked repo) | |
| F2.AC7 | F2.AC7 confirmed delete calls the cascade for the trip (handler, mocked services) | Database: the cascade removes people, expenses, shares and payments and nothing else |
| F2.AC8 | | Full UI: cancel keeps the trip (component test in F2.T8) |
| F2.AC9 | F2.AC9 another user's trip returns not-found and changes nothing (F1 ownership helper, mocked owner) | Full app returns not-found end to end |
| F2.AC10 | F2.AC10 no session gives 401 and does not call the trip handler (F1 guard, mocked session) | |
| F2.AC11 | F2.AC11 no trips gives an empty list (handler, mocked repo) | |
| F2.AC12 | F2.AC12 a deleted trip returns not-found (handler, mocked repo) | Database: the trip row is gone for every user |
| F2.AC13 | F2.AC13 the saved trip record has only name, owner and creation time (handler, mocked repo) | Form asks only for a name (component test in F2.T8) |

Frontend component tests (Vitest and React Testing Library, in F2.T8): F2.AC1 (opens the trip page after create), F2.AC2 and F2.AC3 (messages), F2.AC8 (cancel keeps the trip), F2.AC11 (empty text), F2.AC13 (only a name is asked for).

## Verification
1. `dotnet build` and `dotnet test` pass with 0 errors.
2. In `client/`: `npm run test -- --run`, `npm run lint` and `npm run build` pass.
3. Code review, against a real database: list filter, cascade delete, not-found for another user's trip, and a trip deleted in one browser is not-found in another.
4. Manual check in the running app: create a trip, open it, cancel a delete, confirm a delete, and log out and back in.

## Needs a person's approval
- **Database migrations:** the Trips table and its migration (F2.T1).
- **Authentication:** wiring the F1 session guard onto the trip endpoints (F2.T7).
- **Deleting data:** the delete cascade removes user data. It is required by F2.R6, but the cascade code path needs a review.

## Risks and conflicts
- **Conflict resolved: F2.T7 reuses F1 code.** The earlier plan had a new `TripAccessFilter` for session and ownership. F1 already built `SessionGuardFilter` and `TripOwnershipHelper`, so the new task reuses them. Owner: this plan (2026-12-03).
- **Dependency: the cascade depends on F3 to F6.** Until those tables exist, the cascade only removes trips and rows that exist. Each later feature must register its child-row delete with `TripDeletion`. Owner: the F3 to F6 plans.
- **Deviation: audit fields.** `UpdatedAt` and `UpdatedBy` are added to `Trips` although the spec does not name them (2026-11-24 decision). They stay null.
- **Risk: frontend and server name rules must match.** The Zod schema and the server validator both encode F2.R1. A shared test fixture keeps them aligned.
- **Risk: F1 known gaps.** The auth code has not yet had a human review (F1 needs one before merge). F2 builds on it, so that review is a blocker for the merge.

## Open items
None.

## Decisions log
- 2026-11-24: Audit fields on Trips → All four, `UpdatedAt` and `UpdatedBy` left null (user decision on audit fields).
- 2026-11-24: Cascade → one `TripDeletion` service, so each feature registers its child deletes in one place.
- 2026-11-24: Plan approved by the user, including its migrations.
- 2026-12-03: Re-planned after F1 was built. F2.T7 reuses F1's `SessionGuardFilter` and `TripOwnershipHelper` instead of a new `TripAccessFilter`. `CreatedBy` and `UpdatedBy` are nvarchar(320) text, as in F1. Returned to Draft for approval.
- 2026-12-03: Re-approved by the user, including the Trips migration and the F1 reuse in F2.T7.
- 2026-12-04: Gap closed (user decision). The plan's endpoint list had GET /api/trips/{tripId}, but no task built it, so the trip page could not show a trip. Added F2.T7a. Delete returning not found uses the "couldn't be found" message and the list refresh from F2.T8, accepted as is for now.
