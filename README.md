# Vollo — Villa Booking Management System

Vollo is an ASP.NET Core MVC application for browsing villa listings, checking stay availability, and managing reservations. It includes a customer booking flow with Stripe Checkout and an administrative area for managing villas, room numbers, amenities, users, roles, bookings, and dashboard summaries.

The project models the core workflow of a small villa rental operation: guests search by dates, select a stay, reserve an available villa number, and complete payment; administrators maintain inventory and handle the booking lifecycle.

> **Project status:** Source code and local setup instructions are available. This repository does not include a verified public demo URL, deployment configuration, or automated test project. Payment and email integrations require your own credentials.

## Features

### Guest experience

- Browse villa listings with location, guest capacity, size, price per night, amenities, and details.
- Search availability by check-in date and number of nights.
- Register, confirm an email address, sign in, and reset a password through email.
- Create a booking; the app checks whether a villa number is available for every night in the requested stay.
- Pay through a Stripe Checkout session. The booking is marked approved after the confirmation action retrieves the Checkout session and sees a paid status.
- View personal bookings and booking details.
- Download a villa details page as PDF.

### Administration

The `/Admin` area is protected by the `Admin` role. It provides:

- Villa listing management, including image uploads.
- Villa number and amenity management.
- Booking list and status filters, with actions for check-in, check-out, and cancellation.
- User and role management, including account lock/unlock controls.
- Dashboard summaries and charts for bookings, users, revenue, and recent customer activity.

### Booking and payment workflow

1. A guest chooses a check-in date and stay length, and the application filters villas according to room availability.
2. On submission, the application checks room availability across all requested nights and creates a pending booking in a database transaction.
3. The application creates a Stripe Checkout session in **USD** and redirects the guest to Stripe.
4. The confirmation page retrieves the Checkout session. If Stripe reports the session as paid, the booking status is updated to approved.
5. An administrator can assign/check in a villa number, check the guest out, or cancel the booking.

The code does not contain a Stripe webhook endpoint. The confirmation step depends on the guest returning to the application, so configure and test this integration carefully before using it beyond local development.

## Architecture and technology

The solution is organized into five projects:

| Project | Responsibility |
| --- | --- |
| `Vollo.Mvc` | ASP.NET Core MVC application, Razor views, controllers, admin area, authentication setup, and app services |
| `Vollo.Application` | Repository and unit-of-work interfaces |
| `Vollo.Domain` | Domain entities, including villas, villa numbers, amenities, bookings, and users |
| `Vollo.Infrastructure` | EF Core `AppDbContext`, SQL Server persistence, entity configuration, repositories, and migrations |
| `Vollo.Utilities` | Shared constants, status values, roles, and helper extensions |

**Verified stack:** C#, .NET 9, ASP.NET Core MVC, Entity Framework Core 9, SQL Server, ASP.NET Core Identity, Stripe.net, Mapster, Bootstrap, jQuery, DataTables, and ApexCharts. Rotativa.AspNetCore is used for villa PDF output.

The MVC project uses repository interfaces and a Unit of Work backed by EF Core. Identity is configured with application roles, and the admin controllers require the `Admin` role.

## Repository layout

```text
Vollo2.sln
Vollo.Mvc/              Web app, controllers, Razor views, static assets
  Areas/Admin/          Role-protected administration screens
  Controllers/          Guest-facing MVC controllers
  Services/             Email, image upload, and dashboard services
  wwwroot/              CSS, JavaScript, and uploaded/static images
Vollo.Application/      Persistence abstractions
Vollo.Domain/           Domain entities
Vollo.Infrastructure/   EF Core context, repositories, migrations
Vollo.Utilities/        Shared constants and helpers
```

## Prerequisites

- .NET 9 SDK
- SQL Server (local SQL Server, LocalDB, or another SQL Server instance)
- Stripe account and API secret key to exercise checkout
- SMTP account to exercise registration confirmation and password-reset emails
- EF Core CLI (`dotnet-ef`) for applying migrations

Install the EF Core CLI if it is not already available:

```bash
dotnet tool install --global dotnet-ef --version 9.0.9
```

## Configuration

The application reads the connection string `ConnectionStrings:constr`, Stripe settings under `StripeKeys`, and email settings under `EmailSettings`. The checked-in settings contain blank integration credentials; do not commit real credentials.

Use .NET User Secrets for local development. The MVC project already defines a User Secrets ID.

```bash
dotnet user-secrets set "ConnectionStrings:constr" "Server=.;Database=Vollo;Trusted_Connection=True;TrustServerCertificate=True;" --project Vollo.Mvc
dotnet user-secrets set "StripeKeys:SecretKey" "<your-stripe-test-secret-key>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:From" "<sender-email>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:SmtpServer" "<smtp-server>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:Port" "587" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:Username" "<smtp-username>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:Password" "<smtp-password-or-app-password>" --project Vollo.Mvc
```

Replace the connection string with one for your SQL Server instance. For a remote database, use a protected connection string and appropriate TLS settings. The Stripe Checkout flow uses the secret key server-side and creates USD sessions. Email settings are needed for account confirmation and password reset.

Environment variables can also supply configuration, using double underscores in place of colons; for example `ConnectionStrings__constr` and `StripeKeys__SecretKey`.

## Database and migrations

EF Core migrations are included in `Vollo.Infrastructure/Migrations`. Create the database and apply all checked-in migrations from the repository root:

```bash
dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc
```

The infrastructure project contains EF Core seed configuration for roles, user data, and villa records. Review the seed configuration and generated records before using a shared or production database; this repository does not document a production seeding procedure.

To add a migration after changing the model:

```bash
dotnet ef migrations add <MigrationName> --project Vollo.Infrastructure --startup-project Vollo.Mvc
```

## Run locally

From the repository root, after configuring SQL Server and applying migrations:

```bash
dotnet restore Vollo2.sln
dotnet run --project Vollo.Mvc
```

The checked-in launch settings define local Development URLs:

- `http://localhost:5020`
- `https://localhost:7268`

Open the URL printed by `dotnet run`. To access `/Admin`, use an account assigned the `Admin` role. No safe, documented default admin sign-in is provided in this README; configure an administrator using a controlled local setup.

## Screenshots

The repository contains application imagery and uploaded listing assets, but no verified screenshots of the running application. Add genuine screenshots here after running the app locally. Suggested captures:

```text
<!-- Replace these placeholders with screenshots captured from the running application. -->
![Villa search and availability](docs/images/villa-search.png)
![Villa details and booking](docs/images/villa-details.png)
![Admin dashboard](docs/images/admin-dashboard.png)
```

## API and documentation

This repository is an MVC/Razor application. No Swagger/OpenAPI configuration, standalone API documentation, or API project was found in the checked-in source. Some admin pages load JSON data for their tables and charts, but these are application endpoints rather than a documented public API.

## Testing

No test project or automated test instructions are included in the repository. Build the solution locally with:

```bash
dotnet build Vollo2.sln
```

## Deployment and demo

No deployment manifests, CI/CD workflow, or verified live demo URL are included in this repository. Deployment status should be updated here only after the application has been deployed and the URL has been confirmed.

## Security and project limitations

- Keep Stripe and SMTP credentials out of source control; use User Secrets locally and an appropriate secret store in hosted environments.
- Use Stripe test credentials while developing and verify the complete payment flow in your own environment.
- The current payment confirmation path checks Stripe when the browser returns to the application; no webhook handler is present in the repository.
- Admin access is role-based. Set up administrator accounts deliberately and do not assume the seed data represents a safe production account configuration.
- Uploaded user and villa images are stored under `Vollo.Mvc/wwwroot/Uploads`; hosted deployments need persistent storage or another configured file-storage strategy if uploads must survive redeployments.
- The villa PDF action uses Rotativa, while its startup configuration is commented out in the current `Program.cs`; PDF generation may need local `wkhtmltopdf`/Rotativa setup before it works in a fresh environment.
- This README documents inspected source behavior; it is not a claim that the application has undergone a production security review.

## Author

**Mohammed Abdelaleem** — [GitHub profile](https://github.com/mohammedabdelaleem)

Add a verified LinkedIn profile link here if you want recruiters to reach you there.
