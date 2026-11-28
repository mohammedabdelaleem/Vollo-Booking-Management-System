using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;

namespace Vollo.Mvc.Controllers;

public class AuthController
	(UserManager<ApplicationUser> userManager,
	SignInManager<ApplicationUser> signInManager,
	RoleManager<ApplicationRole> roleManager,
	IEmailService emailService,
	IFileService fileService,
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

		if (await _userManager.Users.AnyAsync(x => x.Email == model.RegisterReq.Email, cancellationToken))
		{
			ModelState.AddModelError("Email.Duplicate", "This Email Is Found");
			model.Roles = await _roleManager.Roles.Where(x => !x.IsDeleted).ToListAsync(cancellationToken);
			return View(model);
		}


		string imageName=string.Empty;
		if (file != null)
			 imageName = await _fileService.UploadImageAsync(file, "Users", cancellationToken: cancellationToken);
		

		// create new user
		var user = new ApplicationUser
		{
			FullName = model.RegisterReq.FullName,
			Email = model.RegisterReq.Email,
			UserName = model.RegisterReq.Email,
			PhoneNumber = model.RegisterReq.Phone,
			ImageName = imageName,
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

		var confirmationLink = Url.Action(
			nameof(ConfirmEmail),
			"Auth",
			new { userId = user.Id, token },
			protocol: Request.Scheme);

		var subject = "Confirm your email - Vollo";
		var body = $"Hi {user.FullName},<br/>" +
				   $"Please confirm your account by clicking this link: <a href='{confirmationLink}'>Confirm Email</a>";

		await _emailService.SendEmailAsync(user.Email!, subject, body);

		// Show a view that tells the user to check their email
		return View("RegisterConfirmation");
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

			return string.IsNullOrEmpty(returnUrl) ? Redirect("~/") : Redirect(returnUrl);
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
			var resetLink = Url.Action("ChangePassword", "Auth", new { email = user.Email, token = resetToken }, Request.Scheme);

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


		return View(new ChangePasswordVm { Email = email, Token = token, NewPassword = "xxx", ConfirmedPassword = "xxx" });
	}


	[HttpPost]
	[ValidateAntiForgeryToken]
	public async Task<IActionResult> ChangePassword(ChangePasswordVm model)
	{
		//if (!ModelState.IsValid)
		//	{
		//		ModelState.AddModelError("", "Something Went Wrong");
		//		return View(model); 
		//	}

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
