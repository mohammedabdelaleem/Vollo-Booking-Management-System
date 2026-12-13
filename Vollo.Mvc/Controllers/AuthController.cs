using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Vollo.Mvc.Controllers;

public class AuthController
	(UserManager<ApplicationUser> userManager,
	SignInManager<ApplicationUser> signInManager,
	RoleManager<ApplicationRole> roleManager,
	IEmailService emailService,
	IFileService fileService,
	IAppLinks links,
	ILogger<AuthController> logger) : Controller
{
	private readonly UserManager<ApplicationUser> _userManager = userManager;
	private readonly SignInManager<ApplicationUser> _signInManager = signInManager;
	private readonly RoleManager<ApplicationRole> _roleManager = roleManager;
	private readonly IEmailService _emailService = emailService;
	private readonly IFileService _fileService = fileService;

	public async Task<IActionResult> Register(string returnUrl = null)
	{
		ViewBag.ReturnUrl = returnUrl;
		var registerRequestVm = new RegisterVm
		{
			Roles = await _roleManager.Roles.Where(x => !x.IsDeleted).ToListAsync()
		};

		return View(registerRequestVm);
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	[EnableRateLimiting(RateLimits.Auth)] // #LEARN-17
	public async Task<IActionResult> Register(RegisterVm model,IFormFile? file, string returnUrl = null, CancellationToken cancellationToken = default)
	{
		// Validate the photo before creating anything, so the user gets a normal form
		// error instead of a crash. #LEARN-03
		if (file != null && await ImageRules.DetectExtensionAsync(file, cancellationToken) is null)
			ModelState.AddModelError("file", ImageRules.ErrorMessage);

		if (!ModelState.IsValid)
		{
			model.Roles = await _roleManager.Roles.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
			return View(model);
		}

		if (await _userManager.FindByEmailAsync(model.RegisterReq.Email) is { } existing)
		{
			// An admin may be told that the account exists.
			if (User.IsInRole(DefaultRoles.Admin))
			{
				ModelState.AddModelError("Email.Duplicate", "This Email Is Found");
				model.Roles = await _roleManager.Roles.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
				return View(model);
			}

			// SECURITY - Account enumeration again, this time on the sign-up form.
			// A visitor sees the same page as for a new account. Only the owner of the
			// mailbox learns that an account already exists. #LEARN-14
			await TrySendEmailAsync(existing, "You already have an account - Vollo",
				"Someone tried to register with this email address. You already have an account, " +
				"so sign in, or use \"Forgot password\". If it wasn't you, ignore this email.");

			return View("RegisterConfirmation");
		}

		// create new user
		var user = new ApplicationUser
		{
			FullName = model.RegisterReq.FullName,
			Email = model.RegisterReq.Email,
			UserName = model.RegisterReq.Email,
			PhoneNumber = model.RegisterReq.Phone,
			ImageName = string.Empty,
			CreatedAt = DateTime.UtcNow,
		};

		var result = await _userManager.CreateAsync(user, model.RegisterReq.Password);

		if (result.Succeeded)
		{

			// SECURITY - Never trust a role that comes from the browser.
			// Problem: the role dropdown is only *shown* to admins, but hiding an input in a view
			// protects nothing. Anyone can add "RegisterReq.Role=Admin" to the POST request
			// (with dev tools, curl or Postman) and model binding will accept it.
			// This is called "over-posting" or "mass assignment".
			// Fix: decide on the SERVER. The posted role is used only when the current user is
			// already an Admin. Everybody else always becomes a Member.
			// We also stop creating roles that don't exist, because a request must never
			// be able to invent new roles. #LEARN-01
			var selectedRole = DefaultRoles.Member;

			if (User.IsInRole(DefaultRoles.Admin) && !string.IsNullOrWhiteSpace(model.RegisterReq.Role))
			{
				var requestedRole = model.RegisterReq.Role;

				if (await _roleManager.Roles.AnyAsync(x => x.Name == requestedRole && !x.IsDeleted, cancellationToken))
					selectedRole = requestedRole;
			}

			// The built-in Member role is created if the database doesn't have it yet. #LEARN-01
			if (!await _roleManager.RoleExistsAsync(selectedRole))
				await _roleManager.CreateAsync(new ApplicationRole { Name = selectedRole });

			await _userManager.AddToRoleAsync(user, selectedRole);

			// RELIABILITY - Save files only AFTER the account exists. Before, a rejected
			// sign-up (a weak password, say) left its photo on the disk forever. #LEARN-17
			if (file != null)
			{
				try
				{
					user.ImageName = await _fileService.UploadImageAsync(file, "Users", cancellationToken: cancellationToken);
					await _userManager.UpdateAsync(user);
				}
				catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
				{
					// A missing photo shouldn't break the sign-up.
					logger.LogError(ex, "Couldn't save the photo for user {UserId}", user.Id);
				}
			}

			// confirm email
			return await ConfirmEmail(user);
		}

		foreach (var error in result.Errors)
		{
			ModelState.AddModelError("", error.Description);
		}

		model.Roles = await _roleManager.Roles.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
		return View(model);
	}

	private async Task<IActionResult> ConfirmEmail(ApplicationUser user)
	{
		// Generate email confirmation token
		var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

		// The site's address comes from configuration, not from the request. #LEARN-10
		var confirmationLink = links.Absolute(Request,
			Url.Action(nameof(ConfirmEmail), "Auth", new { userId = user.Id, token })!);

		var subject = "Confirm your email - Vollo";
		// The name was typed by a user, so encode it before putting it into HTML. #LEARN-14
		var body = $"Hi {System.Net.WebUtility.HtmlEncode(user.FullName)},<br/>" +
				   $"Please confirm your account by clicking this link: <a href='{confirmationLink}'>Confirm Email</a>";

		await TrySendEmailAsync(user, subject, body);

		// Show a view that tells the user to check their email
		return View("RegisterConfirmation");
	}

	// An email server can be down. That must not crash the page, and showing the error only
	// for some emails would reveal which accounts exist. We log it instead. If the first
	// confirmation email is lost, signing in with the right password sends a new one. #LEARN-14
	private async Task TrySendEmailAsync(ApplicationUser user, string subject, string body)
	{
		try
		{
			await _emailService.SendEmailAsync(user.Email!, subject, body);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Couldn't send an email to user {UserId}", user.Id);
		}
	}

	public async Task<IActionResult> ConfirmEmail(string userId, string token)
	{
		if (userId == null || token == null)
			return RedirectToAction("Index", "Home");

		var user = await _userManager.FindByIdAsync(userId);
		if (user == null)
			return NotFound("User not found");

		var result = await _userManager.ConfirmEmailAsync(user, token);
		if (result.Succeeded)
		{
			TempData["success"] = "Email Confirmed Successfuly";
			return View("ConfirmEmailSuccess");
		}

		TempData["success"] = "Error While Confirming Email";
		return View("ConfirmEmailFailed");
	}


	public IActionResult Login(string returnUrl = null)
	{
		ViewBag.ReturnUrl = returnUrl;
		return View(new LoginRequestVm());
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[EnableRateLimiting(RateLimits.Auth)] // #LEARN-17
	public async Task<IActionResult> Login(LoginRequestVm request, string returnUrl = null, CancellationToken cancellationToken = default)
	{
		if (!ModelState.IsValid)
			return View(request);

		var user = await _userManager.FindByEmailAsync(request.Email);
		if (user == null)
		{
			// don't tell the user why failed login attempt , may be he is a hacker
			ModelState.AddModelError(string.Empty, "Invalid login attempt.");
			return View(request);
		}

		// Ensure lockout is enabled for this user
		// If it’s true, the user account can be locked out (temporarily disabled) after multiple failed login attempts.
		// If it’s false, no matter how many times the user enters the wrong password, the lockout mechanism will not be applied.
		if (!user.LockoutEnabled)
		{
			await _userManager.SetLockoutEnabledAsync(user, true);
		}

		var loginResult = await _signInManager.PasswordSignInAsync(
			user.UserName!,
			request.Password,
			isPersistent: true,   // Keep the user logged in
			lockoutOnFailure: true // Count failed attempts toward lockout
		);

		if (loginResult.Succeeded)
		{

	  if(await _userManager.IsInRoleAsync(user,DefaultRoles.Admin))
		return RedirectToAction("Index","Home", new {area=DefaultRoles.Admin});

			// SECURITY - "Open redirect".
			// Problem: /Auth/Login?returnUrl=https://evil.com sent the user to evil.com right
			// after a real sign-in. A fake copy of our login page there could steal the
			// password.
			// Fix: follow the address only if it points inside our own site. #LEARN-13
			return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect("~/");
		}

		if (loginResult.IsLockedOut)
		{
			ModelState.AddModelError(string.Empty, "Your account has been locked. Please try again later.");
			return View(request);
		}

		if (loginResult.IsNotAllowed)
		{
			//ModelState.AddModelError(string.Empty, "You are not allowed to login. Please confirm your email or contact support.");
			//return View(request);

			// SECURITY - "Not allowed" (email not confirmed) is answered BEFORE the password
			// is checked. So anyone who knew an email address could make us send mail to it,
			// and learn that the account exists. Check the password ourselves, and count
			// wrong guesses toward lockout. #LEARN-14
			if (await _userManager.IsLockedOutAsync(user))
			{
				ModelState.AddModelError(string.Empty, "Your account has been locked. Please try again later.");
				return View(request);
			}

			if (!await _userManager.CheckPasswordAsync(user, request.Password))
			{
				await _userManager.AccessFailedAsync(user);
				ModelState.AddModelError(string.Empty, "Invalid login attempt.");
				return View(request);
			}

			return await ConfirmEmail(user);
		}

		if (loginResult.RequiresTwoFactor)
		{
			// redirect to 2FA page if you support 2FA
			return RedirectToAction("SendCode", new { ReturnUrl = returnUrl, RememberMe = true });
		}

		// Default: invalid login
		ModelState.AddModelError(string.Empty, "Invalid login attempt.");
		return View(request);
	}


	// Signing out changes state too. As a GET, any site could sign your users out just by
	// redirecting them here, so it needs a POST with the token. #LEARN-05
	[HttpPost]
	public async Task<IActionResult> Logout()
	{
		await _signInManager.SignOutAsync();
		return Redirect("~/");
	}

	public IActionResult AccessDenied()
	{
		return View();
	}


	public IActionResult VerifyEmail()
	{
		return View();
	}

	[HttpPost]
	[ValidateAntiForgeryToken]
	[EnableRateLimiting(RateLimits.Auth)] // #LEARN-17
	public async Task<IActionResult> VerifyEmail(VerifyEmailVm model)
	{
		if (!ModelState.IsValid)
			return View(model);

		// SECURITY - "Account enumeration".
		// Problem: "User Not Found" told anyone which emails have an account here. Attackers
		// collect such lists for password guessing and phishing.
		// Fix: give the SAME answer whether the account exists or not. The SentEmail page
		// says "If an account exists for that address...".
		// Limitation: sending an email takes time, so a careful attacker may still measure
		// the difference. A background email queue would close that gap. #LEARN-09
		if (await _userManager.FindByEmailAsync(model.Email) is { } user)
		{
			var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
			// This link carries a secret, so its address must come from us. #LEARN-10
			var resetLink = links.Absolute(Request,
				Url.Action("ChangePassword", "Auth", new { email = user.Email, token = resetToken })!);

			var subject = "Reset Password";
			var body = $"Please Reset Your Password By Clicking Here: <a href='{resetLink}'>Reset Password</a>";

			try
			{
				await _emailService.SendEmailAsync(user.Email!, subject, body);
			}
			catch (Exception ex)
			{
				// An email error happens only for real accounts. Showing it would reveal
				// that the account exists, so we log it for ourselves instead. #LEARN-09
				logger.LogError(ex, "Couldn't send a password reset email to user {UserId}", user.Id);
			}
		}

		return RedirectToAction("SentEmail");
	}


	public IActionResult SentEmail()
	{
		return View();
	}

	public IActionResult ChangePassword(string email, string token)
	{
		if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
			return RedirectToAction(nameof(VerifyEmail));


		// The password boxes start empty. The old code filled them with "xxx". #LEARN-17
		return View(new ChangePasswordVm { Email = email, Token = token });
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	[EnableRateLimiting(RateLimits.Auth)] // #LEARN-17
	public async Task<IActionResult> ChangePassword(ChangePasswordVm model)
	{
		// This check was commented out, so empty values reached Identity and could crash
		// the page. Always check ModelState before using a model. #LEARN-17
		if (!ModelState.IsValid)
			return View(model);

		// The reset form must not reveal accounts either. An unknown email gets the same
		// message as a bad token. #LEARN-09
		const string invalidLink = "This reset link is invalid or has expired. Request a new one.";

		if (await _userManager.FindByEmailAsync(model.Email) is not { } user)
		{
			ModelState.AddModelError("", invalidLink);
			return View(model);
		}


		var resetResult = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);
		if (!resetResult.Succeeded)
		{
			// Identity's "Invalid token." text is replaced with our shared message.
			// Other errors, such as password rules, appear only with a valid token. #LEARN-09
			foreach (var error in resetResult.Errors)
				ModelState.AddModelError("", error.Code == "InvalidToken" ? invalidLink : error.Description);

			return View(model);
		}


		return RedirectToAction("Login");

	}

}
