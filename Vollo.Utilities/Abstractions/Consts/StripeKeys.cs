	namespace Vollo.Utilities.Abstractions.Consts;

public class StripeKeys
{
	public string SecretKey { get; set; }
	public string PublishableKey { get; set; }

	// Stripe gives you this ("whsec_...") when you create a webhook endpoint. #LEARN-12
	public string? WebhookSecret { get; set; }
}
