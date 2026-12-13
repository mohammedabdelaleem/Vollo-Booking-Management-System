using Microsoft.AspNetCore.DataProtection;

namespace Vollo.Mvc;

public static class DependencyInjection
{
  public static IServiceCollection AddDependencies(this IServiceCollection services, IConfiguration configuration)
  {

    // SECURITY - CSRF (Cross-Site Request Forgery) protection for the whole app.
    // The attack: your browser sends the login cookie with requests to this site, even a
    // request started by another website. That site could submit a hidden form such as
    // "cancel booking 5" while you are signed in here.
    // Modern browsers already help: the Identity cookie is "SameSite=Lax" by default, so it
    // is NOT sent with a POST or an <img> from another site. It IS sent when another site
    // navigates you here with a GET, and "same site" includes your other subdomains.
    // So we don't rely on the cookie setting alone.
    // The defence: our forms include a secret token that other sites can't read, and the
    // server rejects a POST without it. This filter checks the token on every unsafe
    // method (POST, PUT, PATCH, DELETE), so a new action can't forget it. #LEARN-05
    services.AddControllersWithViews(options =>
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

    services.AddAuthConfig(configuration);
    services.AddAuthRateLimit(); // #LEARN-17

    // DEPLOYMENT - A hosting service or monitor calls /health to ask "are you alive?". It
    // checks that the app answers, not that the database works. #LEARN-19
    services.AddHealthChecks();

    // DEPLOYMENT - "Data protection keys" encrypt login cookies, anti-forgery tokens and
    // email-link tokens. If a server loses the keys on restart or redeploy, everyone is
    // signed out and old links stop working. Point this to a folder that survives. #LEARN-19
    // By default the app's name comes from its folder path, so deploying to another folder
    // would make the saved keys useless. A fixed name avoids that. #LEARN-19
    var dataProtection = services.AddDataProtection().SetApplicationName("Vollo");

    var keysPath = configuration["DataProtection:KeysPath"];
    if (!string.IsNullOrWhiteSpace(keysPath))
      dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

    services
        .AddSessionConfig()
        .AddDatabaseConfig(configuration).
        AddMappsterrConfig();


    services.AddApplicationCookieConfig();


    services.AddOptions<EmailSettings>()
                .BindConfiguration(nameof(EmailSettings))
                .ValidateDataAnnotations()
                .ValidateOnStart();

    services.Configure<StripeKeys>(configuration.GetSection(nameof(StripeKeys)));

    // CONFIGURATION - "Fail fast". Outside Development the app refuses to start without a
    // valid public address. A clear error at startup is better than broken or unsafe
    // email links found later by your users. #LEARN-10
    services.AddOptions<AppOptions>()
                .BindConfiguration(AppOptions.SectionName)
                .Validate<IHostEnvironment>(
                    (options, environment) => environment.IsDevelopment() || AppOptions.IsValidBaseUrl(options.BaseUrl),
                    "App:BaseUrl must be the full public address of the site, such as https://www.example.com")
                .ValidateOnStart();


    #region Adding Custome Services
    services.AddTransient<IEmailService, EmailService>();
    services.AddScoped<IFileService, FileService>();
    services.AddScoped<IDashboardService, DashboardService>();
    services.AddScoped<IUnitOfWork, UnitOfWork>();
    services.AddScoped<IBookingPayments, BookingPayments>(); // #LEARN-12
    services.AddSingleton<IAppLinks, AppLinks>(); // #LEARN-10
    #endregion




    return services;
  }

  private static IServiceCollection AddAuthConfig(this IServiceCollection services, IConfiguration configuration)
  {


    services.AddIdentity<ApplicationUser, ApplicationRole>()
        .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

    services.Configure<IdentityOptions>(options =>
    {

      options.User.RequireUniqueEmail = true;
      options.SignIn.RequireConfirmedAccount = false;
      options.SignIn.RequireConfirmedEmail = false;
      options.SignIn.RequireConfirmedPhoneNumber = false;

      options.Password.RequiredLength = 8;
      options.SignIn.RequireConfirmedEmail = true; // todo 
      options.User.RequireUniqueEmail = true;

      options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
      options.Lockout.MaxFailedAccessAttempts = 3;
      options.Lockout.AllowedForNewUsers = true;


    });




    return services;
  }

  private static IServiceCollection AddDatabaseConfig(this IServiceCollection services, IConfiguration configuration)
  {

    var constr = configuration.GetConnectionString("constr") ??
        throw new InvalidOperationException("There is no Connection String For The 'constr' Key ");

    services.AddDbContext<AppDbContext>(options =>
    {
      options.UseSqlServer(constr);
    });

    return services;
  }

  private static IServiceCollection AddSessionConfig(this IServiceCollection services)
  {
    services.AddSession();
    services.AddHttpContextAccessor();
    services.AddDistributedMemoryCache(); // if any error happend at client , caching the session info at server not client

    return services;
  }

  private static IServiceCollection AddApplicationCookieConfig(this IServiceCollection services)
  {
    services.ConfigureApplicationCookie(option =>
    {
      option.LoginPath = "/Auth/Login";
      option.AccessDeniedPath = "/Auth/AccessDenied";

      option.Cookie.Name = "Cookie";
      option.Cookie.HttpOnly = true;
      option.ExpireTimeSpan = TimeSpan.FromMinutes(800);
      option.ReturnUrlParameter = CookieAuthenticationDefaults.ReturnUrlParameter;
      option.SlidingExpiration = true;
    });

    return services;
  }

  private static IServiceCollection AddMappsterrConfig(this IServiceCollection services)
  {
    var mappingConfigurations = TypeAdapterConfig.GlobalSettings;
    mappingConfigurations.Scan(Assembly.GetExecutingAssembly());

    services.AddSingleton<IMapper>(new Mapper(mappingConfigurations));

    return services;
  }
}
