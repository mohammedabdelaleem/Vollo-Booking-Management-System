namespace Vollo.Mvc.ViewModels;

public record StatusPageVm(
	string Icon,
	string Heading,
	string Message,
	string? ActionText = null,
	string? ActionController = null,
	string? ActionName = null,
	bool IsError = false);
