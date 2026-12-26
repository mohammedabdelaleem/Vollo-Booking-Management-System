# Vollo – Villa Booking Management System

A villa reservation web application built with **ASP.NET Core 9 MVC**, **Entity Framework Core** and **SQL Server**. Guests check availability, book a villa and pay online with Stripe. Administrators manage villas, rooms, amenities, users and the full booking lifecycle from a dedicated dashboard.

[![build](https://github.com/mohammedabdelaleem/Vollo-Booking-Management-System/actions/workflows/build.yml/badge.svg)](https://github.com/mohammedabdelaleem/Vollo-Booking-Management-System/actions/workflows/build.yml)
![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-ASP.NET%20Core%20MVC-239120)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Stripe](https://img.shields.io/badge/Payments-Stripe%20Checkout-635BFF?logo=stripe&logoColor=white)

## Table of Contents

- [Key Features](#key-features)
- [Application Screenshots](#application-screenshots)
- [Technologies Used](#technologies-used)
- [Architecture Overview](#architecture-overview)
- [Core Business Workflows](#core-business-workflows)
- [Database Overview](#database-overview)
- [Project Structure](#project-structure)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [Deployment](#deployment)
- [Automated Checks](#automated-checks)
- [Known Limitations](#known-limitations)
- [Future Improvements](#future-improvements)
- [Learning Notes](#learning-notes)

## Key Features

**Guests**
- Browse villas with location, capacity, size, price and amenities
- Search availability by check-in date and number of nights (1–10), with the total price for the stay
- Book and pay through Stripe Checkout, then follow bookings under **My bookings**
- Register with email confirmation and reset a forgotten password

**Administrators**
- Dashboard with booking, user and revenue figures and ApexCharts graphs
- Booking management by status (pending, confirmed, checked in, completed, cancelled), with check-in, check-out and cancellation
- Manage villas, villa numbers (the physical rooms), amenities and villa images
- Manage users and roles, including locking and unlocking accounts

## Application Screenshots

Captured from the running application with its development data. One demo administrator account was created only to capture the admin pages.

### Home and availability search
Guests choose a check-in date and number of nights. The check-out date is calculated for them.

![Home page with the availability planner](docs/screenshots/home.png)

### Availability results
Each villa shows whether it is free for the whole stay, the nightly price and the total for the selected nights.

![Villa availability results for a three-night stay](docs/screenshots/availability-results.png)

### Booking checkout
Signed-in guests confirm their details. The server calculates the price before sending them to Stripe.

![Booking checkout page with the stay summary](docs/screenshots/booking-checkout.png)

### Admin dashboard
Totals for confirmed bookings, users and revenue, plus activity over the last 40 days.

![Admin dashboard with charts](docs/screenshots/admin-dashboard.png)

### Booking management
Administrators filter bookings by status and open any booking to manage it.

![Admin bookings list filtered by status](docs/screenshots/admin-bookings.png)

### Booking details
The booking's progress, stay dates, assigned villa number and guest details.

![Booking details page](docs/screenshots/booking-details.png)

## Technologies Used

| Area | Technologies |
|---|---|
| Backend | C#, ASP.NET Core 9 MVC (with an Admin area), ASP.NET Core Identity |
| Data | Entity Framework Core 9, SQL Server, Mapster |
| Payments | Stripe.net (Checkout Sessions and webhooks) |
| Frontend | Razor views, Bootstrap 5, Bootstrap Icons, jQuery, jQuery Validation, DataTables, ApexCharts, SweetAlert2, CKEditor 5 |
| Other | Rotativa (optional PDF brochure), ASP.NET Core rate limiting, health checks, GitHub Actions |

## Architecture Overview

The solution is split into five projects. The web project holds the controllers, views and services; the other projects hold the entities, the data-access contracts, the EF Core implementation and shared business rules.

```mermaid
flowchart TD
    Mvc["Vollo.Mvc: controllers, views, services"] --> Infra["Vollo.Infrastructure: EF Core, repositories"]
    Mvc --> Util["Vollo.Utilities: constants, booking rules"]
    Infra --> App["Vollo.Application: interfaces"]
    Infra --> Util
    App --> Domain["Vollo.Domain: entities"]
    Util --> Domain
    Infra --> DB[(SQL Server)]
    Mvc --> Stripe[[Stripe]]
```

- **Repository and Unit of Work:** repositories never save on their own. The Unit of Work commits related changes together.
- **Business rules in one place:** `BookingRules` and `SharedData` (in `Vollo.Utilities`) define which bookings occupy a room and which status changes are allowed. Search, checkout and check-in all use these same rules.
- **Role-based access:** the Admin area is restricted to the `Admin` role through ASP.NET Core Identity. Guests can open only their own bookings.

## Core Business Workflows

### Booking and payment

```mermaid
flowchart LR
    A[Choose date and nights] --> B{One room free every night?}
    B -- No --> A
    B -- Yes --> C[Pending booking, room held]
    C --> D[Stripe Checkout]
    D --> E{Stripe reports paid?}
    E -- Yes --> F[Approved]
    E -- Expired or failed --> X[Cancelled]
    F --> G[Checked in]
    G --> H[Completed]
    F -. Admin cancels .-> X
```

1. **Availability.** For every night of the stay, each room of the villa is checked against paid, checked-in and recently held bookings. A villa is available only if one room is free for the whole stay.
2. **Hold.** A new booking is `Pending` and holds its room for 35 minutes. The Stripe checkout page closes after 31 minutes, so a guest can't still be paying after the room is released. Checking availability and saving the booking happen in one serializable database transaction, so two guests can't take the same room.
3. **Payment.** The price comes from the database, never from the browser. The booking becomes `Approved` only when Stripe reports the payment as paid. Stripe's webhook and the success page both confirm it through the same service, and processing the same payment twice changes nothing.
4. **Stay.** An administrator checks the guest in (`CheckedIn`) and later out (`Completed`).

**Refunds are manual.** Cancelling a paid booking doesn't return the money; issue the refund in the Stripe dashboard. If money arrives for a cancelled booking, or no room is left, the app writes a `Critical` log message, so make sure someone watches the logs.

## Database Overview

| Table | Purpose |
|---|---|
| `Villas` | A villa with its description, nightly price, capacity and image |
| `VillaNumbers` | The physical rooms of a villa; key is (`VillaNo`, `VillaId`) |
| `Amenities` | Features that belong to a villa |
| `Bookings` | Stay dates, guest details, price snapshot, status and Stripe references |
| `AspNetUsers`, `AspNetRoles`, … | ASP.NET Core Identity tables |

The schema is managed with EF Core migrations in `Vollo.Infrastructure/Migrations`.

## Project Structure

| Project | What it holds |
|---|---|
| `Vollo.Domain` | Entities such as `Villa`, `VillaNumber`, `Amenity` and `Booking` |
| `Vollo.Application` | Repository and Unit of Work interfaces |
| `Vollo.Infrastructure` | `AppDbContext`, entity configurations, migrations, repositories |
| `Vollo.Utilities` | Shared constants and business rules (`BookingRules`, `SharedData`) |
| `Vollo.Mvc` | Controllers (including the `Admin` area), views, services, static files |

## Getting Started

**You need:** the .NET 9 SDK, SQL Server, a Stripe **test** account and an SMTP account for emails.

```bash
git clone https://github.com/mohammedabdelaleem/Vollo-Booking-Management-System.git
cd Vollo-Booking-Management-System

# Store secrets with user secrets so they never reach Git
cd Vollo.Mvc
dotnet user-secrets set "ConnectionStrings:constr" "Server=.;Database=Vollo;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set "StripeKeys:SecretKey" "<stripe-test-secret-key>"
dotnet user-secrets set "StripeKeys:PublishableKey" "<stripe-test-publishable-key>"
dotnet user-secrets set "EmailSettings:From" "<sender-email>"
dotnet user-secrets set "EmailSettings:Username" "<smtp-username>"
dotnet user-secrets set "EmailSettings:Password" "<smtp-app-password>"
cd ..

# Create the database, then start the site
dotnet tool install --global dotnet-ef --version 9.0.9
dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc
dotnet run --project Vollo.Mvc
```

Open `http://localhost:5020` (or `https://localhost:7268` with the `https` launch profile).

After the first run, add **villa numbers** (rooms) in the admin area. A villa with no rooms always shows as sold out.

To receive Stripe webhooks locally, use the Stripe CLI and put the signing secret it prints into `StripeKeys:WebhookSecret`:

```bash
stripe listen --forward-to https://localhost:7268/stripe/webhook
```

## Configuration

Keep secrets in user secrets (development) or environment variables (production), never in `appsettings.json`. In environment variables, `__` (two underscores) stands for `:`.

| Setting | Needed | Meaning |
|---|---|---|
| `ConnectionStrings:constr` | yes | SQL Server connection string |
| `App:BaseUrl` | in production | Public address, e.g. `https://www.example.com`. Used for email links; outside Development the app won't start without it |
| `StripeKeys:SecretKey`, `StripeKeys:PublishableKey` | yes | Stripe keys |
| `StripeKeys:WebhookSecret` | yes | Signing secret of the Stripe webhook (`whsec_...`) |
| `EmailSettings:From`, `SmtpServer`, `Port`, `Username`, `Password` | yes | Outgoing email. New users can't sign in until they confirm their email |
| `AllowedHosts` | recommended | Your domain only (separate several with `;`) |
| `DataProtection:KeysPath` | see Deployment | A private folder that survives redeploys |

## Deployment

1. **Settings.** Set the values above as environment variables, plus `ASPNETCORE_ENVIRONMENT=Production`.
2. **Keys folder.** Data-protection keys protect login cookies and email links. If your host erases files on restart or redeploy, set `DataProtection__KeysPath` to permanent storage outside `wwwroot`, limit who can read it, and don't commit it. Key files in that folder aren't encrypted by the app.
3. **Behind a proxy** (Nginx, a load balancer, most cloud hosts, containers), set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, but **only** if visitors can't reach the app directly, because the app will then trust those headers. Without it, all visitors may share one rate limit. Some hosts (such as IIS) already handle this.
4. **Database.** Back it up, then apply the migrations:
   ```bash
   dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc --connection "<production connection string>"
   ```
5. **Publish.**
   ```bash
   dotnet publish Vollo.Mvc/Vollo.Mvc.csproj --configuration Release --output publish
   ```
   Uploaded images are saved in `wwwroot/Uploads`. Keep that folder on permanent storage and don't overwrite it on each deploy.
6. **Stripe webhook.** In the Stripe dashboard, add an endpoint for `https://<your-domain>/stripe/webhook` with these events, then copy its signing secret into `StripeKeys__WebhookSecret`:
   - `checkout.session.completed`
   - `checkout.session.async_payment_succeeded`
   - `checkout.session.async_payment_failed`
   - `checkout.session.expired`

**Before real visitors arrive**

- [ ] Change the passwords of the seeded accounts, or remove them. Their password hashes are in the repository (`DefaultUsers.cs`).
- [ ] Open `https://<your-domain>/health`. It should say `Healthy` (this checks the app, not the database).
- [ ] Add villa numbers (rooms) for every villa.
- [ ] Register a test user and check that the confirmation and password-reset emails arrive.
- [ ] With Stripe **test** keys, make a booking, pay, and check that it becomes confirmed and that the webhook shows success in the Stripe dashboard.
- [ ] Check you have the right to use every photo. One villa photo shows a Getty Images watermark.
- [ ] Review the images in `wwwroot/Uploads`. User photos are committed to Git, and files uploaded before upload checks existed were never checked.

## Automated Checks

On every push, GitHub Actions builds the solution. It then creates a throwaway SQL Server LocalDB database from the migrations, starts the app and runs `.github/smoke.py`. The smoke test covers availability search, booking holds, simultaneous booking requests, signed and repeated webhooks, admin status changes, role escalation, open redirects and rate limiting. It doesn't take a real payment, send a real email or create a PDF.

## Known Limitations

- **PDF brochure:** the "Download PDF" button needs the `wkhtmltopdf` program, which isn't included. Until it is present, the button shows "PDF download isn't available right now." To turn it on, put the program in `Vollo.Mvc/wwwroot/Rotativa` and enable the Rotativa setup lines in `Program.cs`. PDF export hasn't been tested.
- Villa and amenity descriptions are shown as raw HTML. Only admins can write them, but a stolen admin account could add a harmful script. An HTML sanitizer would close this.
- The lockout message, and small differences in response time, can still hint that an account exists.
- The sign-in rate limit is counted separately on each server.
- Guests can't cancel or change a booking themselves; an administrator does this.
- There are no unit tests yet; the smoke test above is the only automated test.

## Future Improvements

- Unit and integration tests for the booking rules and payment flow
- Refunds through the Stripe API instead of the dashboard
- Guest self-service cancellation
- A dependable PDF solution, including booking receipts
- Respect the room "availability" flag when allocating rooms
- A public demo deployment

## Learning Notes

The code has comments that explain the problem, the fix and the reason. Search the project for a tag:

| Tag | Topic |
|---|---|
| `#LEARN-01` | Never trust a role sent by the browser |
| `#LEARN-02` | Over-posting; the server calculates prices |
| `#LEARN-03` | Safe file uploads and path traversal |
| `#LEARN-04` | Checking ownership (IDOR) |
| `#LEARN-05` | CSRF and why GET must not change data |
| `#LEARN-06` | Proving that a payment happened |
| `#LEARN-07` | Dashboard dates and query rules |
| `#LEARN-08` | Composite keys |
| `#LEARN-09` | Account enumeration on password reset |
| `#LEARN-10` | Host header poisoning; configuration that fails fast |
| `#LEARN-11` | Double booking, race conditions, transactions |
| `#LEARN-12` | Webhooks, signatures, idempotency |
| `#LEARN-13` | Open redirect |
| `#LEARN-14` | Account enumeration on sign-up and sign-in |
| `#LEARN-15` | Status rules (a state machine) |
| `#LEARN-16` | Limiting input that controls a loop |
| `#LEARN-17` | Rate limiting and form validation |
| `#LEARN-18` | Safe deletes, missing records, protected accounts |
| `#LEARN-19` | CI, smoke tests and deployment settings |

## Author

**Mohammed Abdelaleem** · [GitHub](https://github.com/mohammedabdelaleem) · [LinkedIn](https://www.linkedin.com/in/mohammed-abd-el-aleem-b100992a3/) · mohammedabdelaleem20@gmail.com
