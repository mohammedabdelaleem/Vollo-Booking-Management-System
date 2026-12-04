# Vollo – Villa Booking Management System

A villa reservation web application built with **ASP.NET Core 9 MVC**, **Entity Framework Core** and **SQL Server**. Guests check availability, book and pay online; administrators manage the villas and the full booking lifecycle.

![.NET](https://img.shields.io/badge/.NET-9-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-ASP.NET%20Core%20MVC-239120)
![SQL Server](https://img.shields.io/badge/SQL%20Server-EF%20Core-CC2927)
![Stripe](https://img.shields.io/badge/Payments-Stripe%20Checkout-635BFF?logo=stripe&logoColor=white)

<!-- SCREENSHOTS -->

## Features

**Guests**
- Browse villas with capacity, size, price and amenities
- Check availability by check-in date and number of nights
- Pay through Stripe Checkout and track bookings
- Register with email confirmation and reset a forgotten password

**Administrators**
- Manage villas, villa numbers, amenities and images
- Check guests in and out, and cancel bookings
- Manage users and roles, including account locking
- Follow activity on a dashboard with ApexCharts

## Booking workflow

```mermaid
flowchart LR
    A[Choose date and nights] --> B{Room free every night?}
    B -- No --> A
    B -- Yes --> C[Pending booking]
    C --> D[Stripe Checkout]
    D --> E{Server verifies payment}
    E -- Paid --> F[Approved]
    F --> G[Checked in]
    G --> H[Completed]
    F -. Admin cancels .-> X[Cancelled]
```

## Engineering highlights

- **Room allocation:** each night of the requested stay is checked against approved and checked-in bookings, and one room must be free for the whole period.
- **Payment verification:** the server retrieves the Stripe session and approves the booking only when it is reported as paid.
- **Layered solution:** domain, persistence and web concerns are separated, with Repository and Unit of Work patterns.
- **Role-based access:** the admin area is restricted to the `Admin` role through ASP.NET Core Identity.

## Architecture

```mermaid
flowchart TD
    Mvc["Vollo.Mvc: controllers, views, services"] --> Infra["Vollo.Infrastructure: EF Core, repositories"]
    Mvc --> Util["Vollo.Utilities: constants, helpers"]
    Infra --> App["Vollo.Application: interfaces"]
    Infra --> Util
    App --> Domain["Vollo.Domain: entities"]
    Util --> Domain
    Infra --> DB[(SQL Server)]
    Mvc --> Stripe[[Stripe]]
```

**Stack:** C#, ASP.NET Core MVC, Entity Framework Core 9, SQL Server, ASP.NET Core Identity, Stripe.net, Mapster, Rotativa, Bootstrap, jQuery, DataTables, ApexCharts

## Getting started

**You need:** .NET 9 SDK, SQL Server, a Stripe test key and an SMTP account.

```bash
git clone https://github.com/mohammedabdelaleem/Vollo-Booking-Management-System.git
cd Vollo-Booking-Management-System

# Keep secrets out of source control
dotnet user-secrets set "ConnectionStrings:constr" "Server=.;Database=Vollo;Trusted_Connection=True;TrustServerCertificate=True;" --project Vollo.Mvc
dotnet user-secrets set "StripeKeys:SecretKey" "<stripe-test-secret-key>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:From" "<sender-email>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:Username" "<smtp-username>" --project Vollo.Mvc
dotnet user-secrets set "EmailSettings:Password" "<smtp-app-password>" --project Vollo.Mvc

# Create the database and run
dotnet tool install --global dotnet-ef --version 9.0.9
dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc
dotnet run --project Vollo.Mvc
```

Open `http://localhost:5020`.

## Roadmap

- Stripe webhook, so payment confirmation does not depend on the guest returning
- Stronger server-side validation and authorization checks
- Reservation holds for pending bookings
- PDF villa brochure setup (Rotativa / wkhtmltopdf)
- Automated tests and a public deployment

## Author

**Mohammed Abdelaleem** · [GitHub](https://github.com/mohammedabdelaleem) · [LinkedIn](https://www.linkedin.com/in/mohammed-abd-el-aleem-b100992a3/) · mohammedabdelaleem20@gmail.com
