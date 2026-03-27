# Functional Specification
## Amateur Motorsport Competition Management Platform

**Version:** 1.0  
**Date:** March 2026  
**Status:** Final

---

## 1. Overview

The Amateur Motorsport Competition Management Platform is a web application that enables organisers to create and manage motorsport events, and participants to discover events and register for them. The system covers the full competition lifecycle: event creation → registration → confirmation → results entry → results publication.

The platform is designed for non-professional (amateur) motorsport events such as autocross, hillclimb, rally sprint, and track days.

---

## 2. User Roles

### 2.1 Guest (unauthenticated)
Any visitor to the platform. Operates in "Demo Mode" using a shared demo organiser identity when performing organiser actions.

- Browse and filter public events
- View event details, entry lists, and published results
- Register for open events (as demo driver)
- Access the organiser dashboard (demo data)

### 2.2 Participant
A registered and verified user with the `participant` role.

- All Guest capabilities
- Register for events under their own identity
- View and withdraw their own registrations

### 2.3 Organiser
A registered and verified user with the `organiser` role (granted manually by admin).

- All Participant capabilities
- Create and manage their own events
- Manage registrations (confirm, reject, assign start numbers)
- Enter and publish results

### 2.4 Admin
A user with the `admin` role. Role management is performed directly in the database.

---

## 3. Authentication

### 3.1 Registration
- Required fields: email address, password, display name
- Password stored as BCrypt hash (cost factor 10)
- Account created in inactive state pending email verification

### 3.2 Email Verification
- A unique token is generated and sent via email on registration
- Token expires after 24 hours
- Account is activated on successful verification
- Login is blocked until email is verified

### 3.3 Login
- Credentials: email + password
- On success, a JWT is issued with 7-day expiry
- JWT is stored in an `HttpOnly` cookie named `__msport_session`
- Cookie is `SameSite=None; Secure` in production, `SameSite=Lax` in development

### 3.4 Password Reset
- User requests reset via email
- A time-limited token is sent; user submits new password with token
- Token is single-use and marked used on consumption

### 3.5 Demo Mode
- When no valid session is present, all organiser operations use the pre-seeded demo organiser account (`organiser@demo.com`)
- The navbar displays a "DEMO" badge to indicate this mode
- Demo data is seeded on first startup and persists across restarts

---

## 4. Event Management

### 4.1 Event Lifecycle

Events follow a strict one-directional status progression:

```
Draft → Published → RegistrationOpen → RegistrationClosed → ResultsPublished
                                                         ↘
                                               Cancelled (from any status)
```

| Status | Description |
|--------|-------------|
| **Draft** | Event is being set up; not visible to public |
| **Published** | Event is visible; registration not yet open |
| **RegistrationOpen** | Participants can submit registrations |
| **RegistrationClosed** | Registration window has ended |
| **ResultsPublished** | Final results are public |
| **Cancelled** | Event has been cancelled; optional reason recorded |

Status transitions are triggered manually by the organiser via the dashboard.

### 4.2 Event Types

| Type | Description |
|------|-------------|
| Rally | Stage rally or rally sprint |
| Autocross | Timed solo runs on a closed course |
| Hillclimb | Timed ascent of a hill road |
| TrackDay | Open track driving session |
| Other | Any other format |

### 4.3 Event Fields

| Field | Required | Notes |
|-------|----------|-------|
| Name | Yes | Max 300 characters |
| Event Type | Yes | Enum (see 4.2) |
| Description | No | Free text |
| Venue Name | Yes | Max 300 characters |
| Venue Address | Yes | Max 500 characters |
| Timezone | Yes | IANA timezone string (e.g. `Europe/Zagreb`) |
| Start Date/Time | Yes | |
| End Date/Time | No | |
| Max Capacity | Yes | Integer, controls confirmed registration limit |
| Waitlist Enabled | No | Default false |
| Entry List Visible | No | Controls public display of confirmed entries |
| Registration Opens At | No | |
| Registration Closes At | No | |

### 4.4 Competition Classes

Each event can have one or more competition classes (e.g. Stock, Modified, Group N). Classes have:
- Name (required, unique within event)
- Description (optional)
- Sort order (controls display sequence)

Classes are created when the event is created and are used to categorise registrations and separate results tables.

### 4.5 Custom Fields

Organisers can define custom registration fields with the following types: `text`, `number`, `boolean`, `select`. Each field has a key, label, required flag, and sort order. Custom field responses are stored as JSONB.

### 4.6 Organiser Dashboard

The dashboard lists all events owned by the current user (or demo organiser in demo mode), showing:
- Event name, type, date, capacity fill, and status
- Link to the event management page

### 4.7 Event Management Page

A three-tab interface for managing a specific event:

**Overview Tab**
- Event metadata (status, dates, venue, capacity bar)
- Status transition buttons (e.g. Publish, Open Registration, Close Registration, Publish Results)
- Capacity bar showing confirmed / max
- Export Entry List as CSV

**Registrations Tab**
- Table of all registrations grouped by status (Pending, Confirmed, Waitlisted, Rejected, Withdrawn)
- Status counts shown as badges
- Per-registration actions: Confirm, Reject, Withdraw
- Inline start number assignment
- Class reassignment

**Results Tab**
- Input fields for time (seconds, converted to ms) or score per confirmed entry
- Flag assignment: Finisher, DNS, DNF, DSQ
- Save as draft (persists without publishing)
- Rankings preview (class and overall)
- Publish Results button (irreversible, transitions event to ResultsPublished)

---

## 5. Registration Management

### 5.1 Submission

A participant (or demo driver) can submit a registration for an event in `RegistrationOpen` status. Required fields:

| Field | Notes |
|-------|-------|
| Competition Class | Must be a class defined on the event |
| Vehicle Make | e.g. Subaru |
| Vehicle Model | e.g. Impreza |
| Vehicle Year | 4-digit integer |
| Engine Displacement | In cubic centimetres (cc) |
| Drive Configuration | FWD, RWD, AWD, or 4WD |

On submission:
- If confirmed count < max capacity → status is `Pending`
- If event is full and waitlist is enabled → status is `Waitlisted`
- If event is full and waitlist is disabled → submission is rejected
- Duplicate registrations by the same user for the same event are blocked

### 5.2 Registration Status Machine

```
Pending ──→ Confirmed
Pending ──→ Rejected
Pending ──→ Withdrawn (by participant)
Waitlisted ──→ Withdrawn (by participant)
Waitlisted ──→ Pending (auto-promote when slot opens)
Confirmed ──→ Withdrawn (by participant)
```

Rejected and Withdrawn registrations are terminal states.

### 5.3 Waitlist Promotion

When a confirmed registration is withdrawn, the system automatically promotes the oldest waitlisted registration for that event to `Pending` status.

### 5.4 Start Numbers

Organisers can assign start numbers to confirmed entries via inline editing on the Registrations tab. Start numbers are optional and do not need to be unique.

### 5.5 CSV Export

Organisers can export all confirmed registrations as a CSV file containing: start number, driver name, class, vehicle make, model, year, engine cc, and drive config.

---

## 6. Results

### 6.1 Result Entry

Results can only be entered for events in `RegistrationClosed` or later status. The organiser enters data for each confirmed entry:

- **Flag:** Finisher, DNS (Did Not Start), DNF (Did Not Finish), DSQ (Disqualified)
- **Time:** Entered in seconds with millisecond precision (e.g. `63.457`), stored as integer milliseconds
- **Score:** Alternative to time for non-timed events (decimal)

### 6.2 Result Types

| Type | Description |
|------|-------------|
| Time | Lower is better; ranked ascending |
| Score | Higher is better; ranked descending |

### 6.3 Ranking

Rankings are computed automatically when results are saved:
- **Class rank:** Position within the competition class
- **Overall rank:** Position across all classes
- Only `Finisher` entries receive a rank; DNS/DNF/DSQ entries appear without a rank

### 6.4 Saving vs Publishing

- **Save Draft:** Persists result data and rankings without making them public. Can be done multiple times.
- **Publish Results:** Makes results visible to all users and transitions the event to `ResultsPublished`. This action is irreversible.

### 6.5 Audit Log

Every change to a result record (field name, old value, new value, changed by, timestamp) is recorded in a `result_audit` table.

---

## 7. Public Event Browser

### 7.1 Event Listing

The home page displays all events with status `Published`, `RegistrationOpen`, `RegistrationClosed`, or `ResultsPublished`. Supported filters:

- Event type (Rally, Autocross, Hillclimb, TrackDay, Other)
- Location (partial match on venue address)
- Date range

Results are paginated (12 per page).

### 7.2 Event Detail Page

Shows full event information:
- Name, type, status badge, description
- Venue and date details
- Capacity and registration window
- Competition classes
- Entry list (if `EntryListVisible` is true and event has confirmed entries)
- Published results (if status is `ResultsPublished`)
- Registration form (if status is `RegistrationOpen`)

---

## 8. API

All endpoints are under `/api/v1/`. The API uses JSON with camelCase property names.

### 8.1 Auth Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/auth/register` | Register new account |
| POST | `/auth/verify-email` | Verify email with token |
| POST | `/auth/login` | Login, sets session cookie |
| POST | `/auth/logout` | Clears session cookie |
| GET | `/auth/me` | Returns current user info |
| POST | `/auth/forgot-password` | Request password reset email |
| POST | `/auth/reset-password` | Reset password with token |

### 8.2 Events Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/events` | List public events (filterable, paginated) |
| GET | `/events/my` | List organiser's own events |
| GET | `/events/{id}` | Event detail (public, published only) |
| GET | `/events/{id}/organiser` | Event detail (organiser, includes drafts) |
| POST | `/events` | Create event |
| PATCH | `/events/{id}` | Update event fields or status |
| DELETE | `/events/{id}/cancel` | Cancel event |

### 8.3 Registrations Endpoints

| Method | Path | Description |
|--------|------|-------------|
| POST | `/events/{id}/registrations` | Submit registration |
| GET | `/events/{id}/registrations` | List registrations with status counts |
| GET | `/events/{id}/registrations/export` | Download CSV |
| GET | `/registrations/{id}` | Get single registration |
| PATCH | `/registrations/{id}` | Update status, class, or start number |
| POST | `/registrations/{id}/withdraw` | Withdraw registration |

### 8.4 Results Endpoints

| Method | Path | Description |
|--------|------|-------------|
| GET | `/events/{id}/results` | Get published results |
| GET | `/events/{id}/results/draft` | Get draft results (organiser) |
| PUT | `/events/{id}/results` | Save results (draft) |
| POST | `/events/{id}/results/publish` | Publish results |

### 8.5 Authentication

Authenticated requests are identified by the `__msport_session` HttpOnly cookie containing a JWT. When no valid session is present, requests fall back to the demo organiser identity — no endpoints return 401.

---

## 9. Data Model Summary

| Table | Description |
|-------|-------------|
| `users` | User accounts |
| `user_roles` | User ↔ role assignments |
| `email_verification_tokens` | One-time email verification tokens |
| `password_reset_tokens` | One-time password reset tokens |
| `events` | Competition events |
| `event_classes` | Competition classes per event |
| `event_custom_fields` | Custom registration form fields per event |
| `event_co_organisers` | Additional organisers per event |
| `registrations` | Participant registrations per event |
| `results` | Result records per registration |
| `result_audit` | Audit log of result changes |

All tables live in the `app` PostgreSQL schema.

---

## 10. Technical Architecture

### 10.1 Backend
- **Framework:** ASP.NET Core 8 (C#)
- **Architecture:** Modular monolith — Auth, Events, Entries, Results modules
- **ORM:** Entity Framework Core 8 with Npgsql provider
- **Background Jobs:** Hangfire with PostgreSQL persistence
- **Schema Management:** EF Core migrations applied on startup
- **Auth:** JWT Bearer tokens + HttpOnly cookies

### 10.2 Frontend
- **Framework:** Next.js 14 (App Router, TypeScript)
- **Styling:** Tailwind CSS
- **State:** React hooks (no global state library)
- **API Client:** Fetch wrapper in `/src/lib/api.ts`

### 10.3 Database
- **Engine:** PostgreSQL 16
- **Schema:** Created via EF migrations on first startup
- **Demo Data:** Seeded automatically if the users table is empty

### 10.4 Deployment
- **Frontend:** Vercel (free tier)
- **Backend:** Render (free Web Service, Docker)
- **Database:** Neon (free serverless PostgreSQL)
- **Local:** PostgreSQL via Homebrew; backend via `dotnet run`; frontend via `npm run dev`

---

## 11. Seeded Demo Data

On first startup with an empty database, the system seeds:

### Users
| Email | Password | Role |
|-------|----------|------|
| `organiser@demo.com` | `Demo1234!` | organiser |
| `driver@demo.com` | `Demo1234!` | participant |

### Events
| Event | Status | Type |
|-------|--------|------|
| Zagreb Autocross 2025 | Results Published | Autocross |
| Rijeka Hillclimb 2026 | Registration Open | Hillclimb |
| Split Rally Sprint 2026 | Draft | Rally |

### Registrations & Results
- Zagreb Autocross 2025 has 3 confirmed entries across Stock, Modified, and Open classes with published finishing times
- Rijeka Hillclimb 2026 has 2 confirmed entries in Group N and Group A classes

---

## 12. Business Rules

1. An event's status can only move forward (no rollback), except to Cancelled
2. A user cannot have more than one active registration per event
3. Registrations can only be submitted while event status is `RegistrationOpen`
4. Results can only be saved/published for events in `RegistrationClosed` or later
5. Publishing results is irreversible
6. When a confirmed registration is withdrawn, the oldest waitlisted entry is auto-promoted
7. Event capacity is enforced under a database-level advisory lock to prevent race conditions
8. Draft events are only visible to their owner via the organiser endpoint
9. Entry lists are only publicly shown when `EntryListVisible` is true
10. In demo mode, all write operations are attributed to the demo organiser (`a1000000-0000-0000-0000-000000000001`)
