# Vollo - Villa Booking System

An ASP.NET Core 9 MVC site where guests book villas and pay with Stripe, and admins manage
villas, rooms, amenities, bookings, users and roles.

## Projects

| Project | What it holds |
|---|---|
| `Vollo.Domain` | Entities such as `Villa` and `Booking` |
| `Vollo.Application` | Interfaces (the "contracts") |
| `Vollo.Infrastructure` | EF Core, migrations, repositories |
| `Vollo.Utilities` | Shared constants and business rules (`BookingRules`) |
| `Vollo.Mvc` | Controllers, views, services, static files |

## Run it on your computer

You need the .NET 9 SDK and SQL Server.

1. Set your connection string if the default in `appsettings.json` doesn't fit.
2. Store secrets with "user secrets", so they never reach Git:

   ```bash
   cd Vollo.Mvc
   dotnet user-secrets set "StripeKeys:SecretKey" "sk_test_..."
   dotnet user-secrets set "StripeKeys:PublishableKey" "pk_test_..."
   dotnet user-secrets set "EmailSettings:From" "you@example.com"
   dotnet user-secrets set "EmailSettings:Username" "you@example.com"
   dotnet user-secrets set "EmailSettings:Password" "your-app-password"
   cd ..
   ```

3. Create the database, then start the site:

   ```bash
   dotnet tool install --global dotnet-ef --version 9.0.9
   dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc
   dotnet dev-certs https --trust
   dotnet run --project Vollo.Mvc --launch-profile https
   ```

In Development you can leave `App:BaseUrl` empty. To receive webhooks locally, use the
Stripe CLI and put the signing secret it prints into `StripeKeys:WebhookSecret`:

```bash
stripe listen --forward-to https://localhost:7268/stripe/webhook
```

## Deploy

### 1. Settings

Set these on the server as environment variables. `__` (two underscores) means `:`.

| Variable | Needed | Meaning |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | yes | `Production` |
| `ConnectionStrings__constr` | yes | Production database |
| `App__BaseUrl` | yes | Public address, e.g. `https://www.example.com`. The app won't start without it |
| `AllowedHosts` | recommended | Your domain only, e.g. `www.example.com` (separate several with `;`) |
| `StripeKeys__SecretKey`, `StripeKeys__PublishableKey` | yes | Stripe keys |
| `StripeKeys__WebhookSecret` | yes | Signing secret of your webhook (`whsec_...`) |
| `EmailSettings__From`, `__SmtpServer`, `__Port`, `__Username`, `__Password` | yes | Outgoing email. New users can't sign in until they confirm their email |
| `DataProtection__KeysPath` | see below | A private folder that survives redeploys |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | see below | `true` behind a proxy |

**Keys folder.** These keys protect login cookies and email links. If your host erases files
on restart or redeploy, set `DataProtection__KeysPath` to permanent storage. Keep it
outside `wwwroot`, limit who can read it, and don't commit it. When you set a folder, the
key files aren't encrypted by the app.

**Behind a proxy** (Nginx, a load balancer, most cloud hosts, containers) the app may see the
proxy's address and plain HTTP. Set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Do this
**only** if visitors can't reach the app directly, because it makes the app trust those
headers. Without it, all visitors may share one rate limit. Some hosts (such as IIS) already
handle this; check your host's guide.

### 2. Database

Back up the database first, then apply the migrations:

```bash
dotnet ef database update --project Vollo.Infrastructure --startup-project Vollo.Mvc --connection "<production connection string>"
```

### 3. Publish

```bash
dotnet publish Vollo.Mvc/Vollo.Mvc.csproj --configuration Release --output publish
```

Uploaded images are saved in `wwwroot/Uploads`. Keep that folder on permanent storage and
don't overwrite it with each deploy, or new uploads will be lost.

### 4. Stripe webhook

In the Stripe dashboard, add an endpoint for `https://<your-domain>/stripe/webhook` with
these events, then copy its signing secret into `StripeKeys__WebhookSecret`:

- `checkout.session.completed`
- `checkout.session.async_payment_succeeded`
- `checkout.session.async_payment_failed`
- `checkout.session.expired`

### 5. Before real visitors arrive

- [ ] **Change the passwords of the seeded accounts**, or remove those accounts. Their
      password hashes are in the repository (`DefaultUsers.cs`).
- [ ] Open `https://<your-domain>/health`. It should say `Healthy` (this checks the app, not
      the database).
- [ ] Add villa numbers (rooms) for every villa. A villa with no rooms always shows as sold out.
- [ ] Register a test user and check that the confirmation and password reset emails arrive.
- [ ] With Stripe **test** keys, make a booking, pay, and check that it becomes confirmed.
      Check the webhook shows success in the Stripe dashboard.
- [ ] Check you have the right to use every photo. One villa photo shows a Getty Images watermark.
- [ ] Review the images in `wwwroot/Uploads`. User photos are committed to Git, and files
      uploaded before upload checks existed were never checked.

## How booking and payment work

1. A new booking is `Pending` and holds a room for 35 minutes. Stripe checkout closes after
   31 minutes.
2. Stripe's webhook (or the success page) confirms the payment, and the booking becomes
   `Approved`.
3. An admin checks the guest in (`CheckedIn`), then out (`Completed`).

**Refunds are manual.** Cancelling a paid booking doesn't return money; issue the refund in
the Stripe dashboard. If money arrives for a cancelled booking, or no room is left, the app
writes a `Critical` log message. Make sure someone watches the logs.

## Automatic checks

On every push, GitHub builds the project, then creates a throwaway SQL Server LocalDB
database, starts the app and runs `.github/smoke.py`. It doesn't take a real payment, send a
real email or create a PDF. Of the admin work, it tests only booking check-in, check-out and
cancel.

## PDF download

It needs the `wkhtmltopdf` program, which isn't included. Until it is present, the button
shows "PDF download isn't available right now." To turn it on, put the program in
`Vollo.Mvc/wwwroot/Rotativa` and enable the Rotativa setup lines in `Program.cs`. PDF export
hasn't been tested.

## Known limits

- Villa and amenity descriptions are shown as raw HTML. Only admins can write them, but a
  stolen admin account could add a harmful script. An HTML sanitizer would close this.
- The lockout message, and small differences in response time, can still hint that an
  account exists.
- The sign-in rate limit is counted separately on each server.
- There are no unit tests yet.

## Learning notes

The code has comments that explain the problem, the fix and why. Search the project for a tag:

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
