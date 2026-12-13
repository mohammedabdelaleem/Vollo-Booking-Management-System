using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;
using Stripe.Checkout;

namespace Vollo.Mvc.Controllers;

// RELIABILITY - What is a webhook?
// Problem: we only learned about a payment if the guest's browser came back to our success
// page. If they closed the tab or lost the connection, they had paid but stayed "Pending".
// Fix: Stripe's SERVER calls this address whenever something happens to a checkout. It
// doesn't depend on the guest's browser, and Stripe retries if we don't answer with 2xx.
//
// SECURITY - Anyone on the internet can call this URL, so it can't use a login or an
// anti-forgery token. Instead, Stripe signs each message with a secret that only Stripe and
// our server know. We reject any message whose signature is wrong. #LEARN-12
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class StripeWebhookController(
	IUnitOfWork unitOfWork,
	IBookingPayments payments,
	IOptions<StripeKeys> stripeKeys,
	ILogger<StripeWebhookController> logger) : Controller
{
	[HttpPost("/stripe/webhook")]
	public async Task<IActionResult> Receive(CancellationToken cancellationToken)
	{
		// Stripe is a program, so don't replace error codes with our HTML "not found" page.
		if (HttpContext.Features.Get<IStatusCodePagesFeature>() is { } statusPages)
			statusPages.Enabled = false;

		var secret = stripeKeys.Value.WebhookSecret;
		if (string.IsNullOrWhiteSpace(secret))
		{
			logger.LogError("StripeKeys:WebhookSecret is not set, so the webhook can't be verified.");
			return StatusCode(StatusCodes.Status503ServiceUnavailable);
		}

		// The signature covers the exact text received, so read the raw body.
		using var reader = new StreamReader(Request.Body);
		var json = await reader.ReadToEndAsync(cancellationToken);

		Stripe.Event stripeEvent;
		try
		{
			stripeEvent = Stripe.EventUtility.ConstructEvent(
				json, Request.Headers["Stripe-Signature"], secret, throwOnApiVersionMismatch: false);
		}
		catch (Exception ex) when (ex is Stripe.StripeException or ArgumentException or FormatException or NullReferenceException)
		{
			logger.LogWarning(ex, "Rejected a webhook call with a bad signature.");
			return BadRequest();
		}

		if (stripeEvent.Data.Object is not Session session)
			return Ok();

		// We stored the session id when checkout was created.
		var booking = await unitOfWork.Booking.GetAsync(x => x.StripeSessionId == session.Id, cancellationToken: cancellationToken);
		if (booking is null)
		{
			logger.LogWarning("No booking matches Stripe session {SessionId}", session.Id);
			return Ok();
		}

		try
		{
			switch (stripeEvent.Type)
			{
				case "checkout.session.completed":
				case "checkout.session.async_payment_succeeded":
					await payments.ApplySessionAsync(booking, session, cancellationToken);
					break;

				case "checkout.session.expired":
				case "checkout.session.async_payment_failed":
					await payments.CancelIfPendingAsync(booking.Id, cancellationToken);
					break;
			}
		}
		catch (Exception ex) when (BookingPayments.IsDatabaseConflict(ex))
		{
			// Any answer other than 2xx makes Stripe send the event again later. #LEARN-12
			logger.LogWarning(ex, "Couldn't save the webhook for booking {BookingId} yet", booking.Id);
			return StatusCode(StatusCodes.Status503ServiceUnavailable);
		}

		return Ok();
	}
}
