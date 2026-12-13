using Rotativa.AspNetCore;
using Stripe;
using Vollo.Mvc;

// Prices and dates must look the same on every server, whatever the host's locale is.
var culture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = culture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = culture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDependencies(builder.Configuration);


var app = builder.Build();
if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}


// Handle 404 (page not found)
app.UseStatusCodePagesWithReExecute("/Home/NotFound");

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Must come after UseRouting, so it can see which action was chosen. #LEARN-17
app.UseRateLimiter();

StripeConfiguration.ApiKey = builder.Configuration.GetSection("StripeKeys:SecretKey").Get<string>();

//RotativaConfiguration.Setup("wwwroot", wkhtmltopdfRelativePath: "Rotativa");
//app.UseRotativa();
app.UseAuthentication();
app.UseAuthorization();

app.UseSession();

app.MapHealthChecks("/health"); // #LEARN-19

app.MapControllerRoute(
	name: "admin",
	pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}");


app.Run();