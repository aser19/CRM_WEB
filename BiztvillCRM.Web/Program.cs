using BiztvillCRM.Data;
using BiztvillCRM.Services;
using BiztvillCRM.Services.Interfaces;
using BiztvillCRM.Shared.Enums;
using BiztvillCRM.Shared.Models;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;
using Microsoft.AspNetCore.Authorization;
using System.IO;
using System.Text;
using BiztvillCRM.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

// --- MudBlazor ---
builder.Services.AddMudServices();

// --- MVC Controllers (mobil/API végpontokhoz) ---
builder.Services.AddControllers();
builder.Services.AddScoped<AiJavaslatService>();
builder.Services.AddScoped<MeresiPontMinositesService>();
builder.Services.AddScoped<MeresVerzioWebService>();
builder.Services.AddScoped<MeresMasolatTorlesWebService>();
builder.Services.AddScoped<MeresVerzioTarolo>();
builder.Services.AddScoped<MeresPillanatkepOsszeallito>();
builder.Services.AddScoped<MeresVerzioRogzito>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("ai", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});

// --- Blazor ---
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = true;  // <-- Ez legyen true
    });

// --- Azure SQL + EF Core ---
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<CrmDbContext>(options =>
    options.UseSqlServer(connectionString));

// DbContextFactory a párhuzamos hozzáféréshez
builder.Services.AddDbContextFactory<CrmDbContext>(options =>
    options.UseSqlServer(connectionString), ServiceLifetime.Scoped);

// --- Identity ---
builder.Services.AddIdentity<Felhasznalo, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredLength = 8;
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<CrmDbContext>()
.AddDefaultTokenProviders()
.AddClaimsPrincipalFactory<BiztvillCRM.Web.Services.CustomUserClaimsPrincipalFactory>();

// --- Cookie beállítások ---
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/bejelentkezes";
    options.LogoutPath = "/kijelentkezes";
    options.AccessDeniedPath = "/hozzaferes-megtagadva";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
    // NE legyen OnRedirectToLogin event!
});

// --- JWT Bearer (mobil app / API hitelesítés, a cookie-s webes bejelentkezés mellett) ---
var jwtSection = builder.Configuration.GetSection("Jwt");
var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("Hiányzó Jwt:Key konfiguráció.");
builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"],
            ValidAudience = jwtSection["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = context =>
            {
                if (context.Principal?.IsInRole(FelhasznaloSzerepkor.Ai.ToString()) == true)
                    context.Fail("AI-fiók nem használhatja a mobil API tokent.");
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddScoped<ITokenService, TokenService>();

// --- Auth cascade ---
builder.Services.AddCascadingAuthenticationState();

// --- HTTP Context ---
builder.Services.AddHttpContextAccessor();

// --- Tenant szolgáltatás ---
builder.Services.AddScoped<ITenantService, BiztvillCRM.Web.Services.TenantService>();

// --- Szolgáltatások regisztrálása ---
builder.Services.AddScoped<IUgyfelService, UgyfelService>();
builder.Services.AddScoped<IUgyfelCsoportService, UgyfelCsoportService>();
builder.Services.AddScoped<ITelephelyService, TelephelyService>();
builder.Services.AddScoped<IGyartoService, GyartoService>();
builder.Services.AddScoped<IEszkozService, EszkozService>();
builder.Services.AddScoped<IMeresService, MeresService>();
builder.Services.AddScoped<IMeresTipusService, MeresTipusService>();
builder.Services.AddScoped<IKarbantartasService, KarbantartasService>();
builder.Services.AddScoped<ITanusitvanyService, TanusitvanyService>();
builder.Services.AddScoped<IKepzesService, KepzesService>();
builder.Services.AddScoped<IHitelesitesService, HitelesitesService>();
builder.Services.AddScoped<IHatosagService, HatosagService>();
builder.Services.AddScoped<IMunkaszamTorzsService, MunkaszamTorzsService>();
builder.Services.AddScoped<IJogszabalyService, JogszabalyService>();
builder.Services.AddScoped<IKalibracioService, KalibracioService>();
builder.Services.AddScoped<ITerminalService, TerminalService>();
builder.Services.AddScoped<ICegService, CegService>();
builder.Services.AddAuthenticationCore();
builder.Services.AddScoped<AuthenticationStateProvider, ServerAuthenticationStateProvider>();
builder.Services.AddScoped<IEszkozTipusService, EszkozTipusService>();
builder.Services.AddScoped<IKarbantartasTipusService, KarbantartasTipusService>();
builder.Services.AddScoped<IKotelezoHitelesitesService, KotelezoHitelesitesService>();
// Nav adószám lekérdezés - HttpClient és Service regisztrálása
builder.Services.AddHttpClient(); // HttpClient factory regisztrálása
builder.Services.AddScoped<INavAdoszamService, NavAdoszamService>();
builder.Services.AddScoped<AktualisCegService>();

// --- Munkavédelem szolgáltatások ---
builder.Services.AddScoped<IMunkavedelmiOktatasService, MunkavedelmiOktatasService>();
builder.Services.AddScoped<IKockazatertekelésService, KockazatertekelésService>();
builder.Services.AddScoped<IZonaterkepService, ZonaterkepService>();

// builder.Services.AddScoped<IJedzokonyvPdfService, JedzokonyvPdfService>();
builder.Services.AddScoped<IHvmPdfService, HvmPdfService>();
builder.Services.AddScoped<IHordozhatoPdfService>(sp =>
{
    var meresService = sp.GetRequiredService<IMeresService>();
    var tenantService = sp.GetRequiredService<ITenantService>();
    var cegService = sp.GetRequiredService<ICegService>();
    var felulvizsgaloService = sp.GetRequiredService<IFelulvizsgaloService>();
    var fileStorageService = sp.GetRequiredService<IFileStorageService>();
    return new HordozhatoPdfService(meresService, tenantService, cegService, felulvizsgaloService, fileStorageService);
});
builder.Services.AddScoped<IVbfPdfService, VbfPdfService>();
builder.Services.AddScoped<IVillamNemNormaPdfService, VillamNemNormaPdfService>();
builder.Services.AddScoped<IVillamNormaPdfService, VillamNormaPdfService>();
builder.Services.AddScoped<IEgyMeresPdfService, EgyMeresPdfService>();
builder.Services.AddScoped<IAvkPdfService, AvkPdfService>();
builder.Services.AddScoped<ISzigetelesPdfService, SzigetelesPdfService>(); // <-- SZI TÍPUS
builder.Services.AddScoped<IKepzesTipusService, KepzesTipusService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<ISugoService, SugoService>();
builder.Services.AddScoped<IKepzesSzabalyService, KepzesSzabalyService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IFelulvizsgaloService, FelulvizsgaloService>();
builder.Services.AddScoped<IJegyzokonyvPdfService, JegyzokonyvPdfService>(); // <-- ÚJ SOR
builder.Services.AddScoped<ILyukadasjelzoPdfService, LyukadasjelzoPdfService>(); // <-- ÚJ SOR
builder.Services.AddScoped<IRbExcelImportService, RbExcelImportService>(); // <-- RB TÍPUS
builder.Services.AddScoped<IRbPdfService, RbPdfService>(); // <-- RB TÍPUS
builder.Services.AddSingleton<IFileStorageService>(sp =>
{
    var env = sp.GetRequiredService<IWebHostEnvironment>();
    var logger = sp.GetRequiredService<ILogger<FileStorageService>>();
    return new FileStorageService(env.WebRootPath, logger);
}); // <-- FÁJLKEZELŐ SZOLGÁLTATÁS
builder.Services.AddScoped<IJegyzokonyvJogosultsagService, JegyzokonyvJogosultsagService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IModulJogosultsagService, ModulJogosultsagService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IMunkaszamService, MunkaszamService>(); // A többi service regisztráció mellé
builder.Services.AddScoped<ILyukadasjelzoSzamService, LyukadasjelzoSzamService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IMatricaValidatorService, MatricaValidatorService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IJegyzokonyvOcrService, JegyzokonyvOcrService>(); // <-- ÚJ SZOLGÁLTATÁS
builder.Services.AddScoped<IEszkozSablonService, EszkozSablonService>();
builder.Services.AddScoped<IErintesvedelmiModOsztalyService, ErintesvedelmiModOsztalyService>(); // ÚJ
builder.Services.AddScoped<ITularamvedelemTipusService, TularamvedelemTipusService>(); // ÚJ
builder.Services.AddScoped<IJegyzokonyvSablonService, JegyzokonyvSablonService>(); 
builder.Services.AddScoped<IMellekletJegyzokonyvService, MellekletJegyzokonyvService>();
builder.Services.AddScoped<IMeresCsoportService, MeresCsoportService>();
builder.Services.AddScoped<IHitelesitesCsoportService, HitelesitesCsoportService>();
builder.Services.AddScoped<IUzemeltetoService, UzemeltetoService>(); // <-- ÚJ ÜZEMELTETŐ MODUL
builder.Services.AddScoped<IUzemeltetoSablonFelhasznaloService, UzemeltetoSablonFelhasznaloService>(); // <-- ÜZEMELTETŐ HOZZÁRENDELÉSEK

// === Email szolgáltatások ===
builder.Services.AddScoped<ISmtpBeallitasService, SmtpBeallitasService>();
builder.Services.AddScoped<IEmailSablonService, EmailSablonService>();
builder.Services.AddScoped<IEmailBeallitasService, EmailBeallitasService>();
builder.Services.AddScoped<IEmailKuldoService, EmailKuldoService>();

// === Export szolgáltatás ===
builder.Services.AddScoped<IExportService, ExportService>();
builder.Services.AddScoped<ILejaratErtesitoService, LejaratErtesitoService>();
builder.Services.AddHostedService<EmailErtesitesBackgroundService>();
builder.Services.AddScoped<IMeresCsoportService, MeresCsoportService>();

// Egyszerű authorization, FallbackPolicy NÉLKÜL
builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<IAvkVedelemTipusService, AvkVedelemTipusService>();
builder.Services.AddScoped<IRbVedelmiModService, RbVedelmiModService>();

// === Authorization policies ===
builder.Services.AddAuthorizationCore(options =>
{
    // Modul alapú policies
    options.AddPolicy("RequireMeresek", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Meresek)));
    
    options.AddPolicy("RequireHitelesitesek", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Hitelesitesek)));
    
    options.AddPolicy("RequireKarbantartasok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Karbantartasok)));
    
    options.AddPolicy("RequireMunkavedelem", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Munkavedelem)));
    
    options.AddPolicy("RequireMunkavedelmiOktatasok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.MunkavedelmiOktatasok)));
    
    options.AddPolicy("RequireKockazatertekelesek", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Kockazatertekelesek)));
    
    options.AddPolicy("RequireZonaterkepek", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Zonaterkepek)));
    
    options.AddPolicy("RequireJogszabalyok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Jogszabalyok)));
    
    options.AddPolicy("RequireEmailSablonok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.EmailSablonok)));
    
    options.AddPolicy("RequireKalibraciok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Kalibraciok)));
    
    options.AddPolicy("RequireJegyzokonyvek", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Jegyzokonyvek)));
    
    // Admin-only policies
    options.AddPolicy("RequireAdmin", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.AdminFunkciok, adminOnly: true)));
    
    options.AddPolicy("RequireRiportok", policy =>
        policy.Requirements.Add(new BiztvillCRM.Web.Authorization.ModulRequirement(ModulJogosultsag.Riportok, adminOnly: true)));
});

// Authorization handler regisztrálása
builder.Services.AddScoped<IAuthorizationHandler, BiztvillCRM.Web.Authorization.ModulAuthorizationHandler>();

builder.Services.AddScoped<INyilvanosLekerdezesService, NyilvanosLekerdezesService>();
builder.Services.AddScoped<IVizsgalatiSablonService, VizsgalatiSablonService>();
builder.Services.AddScoped<ILejaroOsszefoglaloService, LejaroOsszefoglaloService>();

var app = builder.Build();

// --- Adatbázis inicializálás + szerepkörök létrehozása ---
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Felhasznalo>>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        // DbInitializer.Initialize(db); <-- TÖRÖLVE
        await SzerepkorokLetrehozasa(roleManager);
        await AdminFelhasznaloLetrehozasa(db, userManager);

        var sugoService = scope.ServiceProvider.GetRequiredService<ISugoService>();
        await sugoService.SeedIfEmptyAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Hiba az adatbázis inicializálása közben.");
        throw;
    }
}

// --- Middleware pipeline ---
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

// ⚠️ FONTOS: UseStaticFiles ELŐBB kell, mint UseAuthentication!
app.UseStaticFiles();

// --- Authentication & Authorization ---
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.UseAntiforgery();

app.MapControllers();

// --- Blazor renderelés ---
app.MapRazorComponents<BiztvillCRM.Web.Components.App>()
    .AddInteractiveServerRenderMode();

// --- Bejelentkezési endpoint (Interactive Server módban a HttpContext válasza már le van zárva,
//     ezért egy valódi HTTP POST végponton keresztül állítjuk be a sütit.) ---
app.MapPost("/account/login", async (HttpContext ctx, SignInManager<Felhasznalo> signInManager, UserManager<Felhasznalo> userManager, ILogger<Program> logger) =>
{
    var form = ctx.Request.Form;
    var usernameOrEmail = form["email"].FirstOrDefault() ?? string.Empty;
    var password = form["password"].FirstOrDefault() ?? string.Empty;
    bool.TryParse(form["rememberMe"].FirstOrDefault(), out var rememberMe);

    logger.LogInformation("Bejelentkezési kísérlet: {UsernameOrEmail}, RememberMe={RememberMe}", usernameOrEmail, rememberMe);

    // Először próbáljuk felhasználónévként
    var user = await userManager.FindByNameAsync(usernameOrEmail);
    
    // Ha nem találtuk, próbáljuk email-ként
    if (user == null)
    {
        user = await userManager.FindByEmailAsync(usernameOrEmail);
    }

    if (user == null)
    {
        logger.LogWarning("Felhasználó nem található: {UsernameOrEmail}", usernameOrEmail);
        return Results.Redirect("/bejelentkezes?hiba=hibas");
    }

    // Ellenőrizzük, hogy aktív-e
    if (!user.Aktiv)
    {
        logger.LogWarning("Inaktív felhasználó próbál belépni: {UsernameOrEmail}", usernameOrEmail);
        return Results.Redirect("/bejelentkezes?hiba=inaktiv");
    }

    if (await userManager.IsInRoleAsync(user, FelhasznaloSzerepkor.Ai.ToString()))
    {
        logger.LogWarning("AI-fiók webes bejelentkezési kísérlete: {UsernameOrEmail}", usernameOrEmail);
        return Results.Redirect("/bejelentkezes?hiba=hibas");
    }

    var result = await signInManager.PasswordSignInAsync(user, password, rememberMe, lockoutOnFailure: false);

    if (result.Succeeded)
    {
        // Utolsó belépés frissítése
        user.UtolsoBelepes = DateTime.Now;
        await userManager.UpdateAsync(user);
        
        logger.LogInformation("Bejelentkezés sikeres: {UserName}", user.UserName);
        return Results.LocalRedirect("/");
    }

    if (result.IsLockedOut)
    {
        logger.LogWarning("A fiók zárolva: {UserName}", user.UserName);
        return Results.Redirect("/bejelentkezes?hiba=zarolt");
    }

    logger.LogWarning("Hibás jelszó: {UsernameOrEmail}", usernameOrEmail);
    return Results.Redirect("/bejelentkezes?hiba=hibas");
}).AllowAnonymous().DisableAntiforgery();  // <-- HOZZÁADVA

// --- Kijelentkezési endpoint ---
app.MapGet("/account/logout", async (HttpContext ctx, SignInManager<Felhasznalo> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Redirect("/bejelentkezes");
}).AllowAnonymous().DisableAntiforgery();  // <-- HOZZÁADVA

app.Run();

// --- Szerepkörök létrehozása ---
static async Task SzerepkorokLetrehozasa(RoleManager<IdentityRole> roleManager)
{
    string[] roles = {
        FelhasznaloSzerepkor.Admin.ToString(),
        FelhasznaloSzerepkor.CegAdmin.ToString(),
        FelhasznaloSzerepkor.Felhasznalo.ToString(),
        FelhasznaloSzerepkor.Megtekinto.ToString(),
        FelhasznaloSzerepkor.Uzemelteto.ToString(),
        FelhasznaloSzerepkor.Ai.ToString()
    };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }
}

// --- Alapértelmezett admin felhasználó létrehozása ---
static async Task AdminFelhasznaloLetrehozasa(CrmDbContext db, UserManager<Felhasznalo> userManager)
{
    if (!db.Cegek.Any())
    {
        var ceg = new Ceg
        {
            Nev = "Biztovill CRM Demo",
            Email = "info@biztovill.hu",
            Aktiv = true,
            Letrehozva = DateTime.Now
        };
        db.Cegek.Add(ceg);
        await db.SaveChangesAsync();
    }

    if (await userManager.FindByEmailAsync("admin@biztovill.hu") == null)
    {
        var ceg = db.Cegek.First();
        var admin = new Felhasznalo
        {
            UserName = "admin@biztovill.hu",
            Email = "admin@biztovill.hu",
            EmailConfirmed = true,
            Nev = "Rendszergazda",
            Aktiv = true,
            Letrehozva = DateTime.Now
        };

        var result = await userManager.CreateAsync(admin, "Admin123!");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, FelhasznaloSzerepkor.Admin.ToString());

            // Cég hozzárendelése a kapcsolótáblán keresztül
            db.FelhasznaloCegek.Add(new FelhasznaloCeg
            {
                FelhasznaloId = admin.Id,
                CegId = ceg.Id,
                Hozzaadva = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
    }
}
// === OCR szolgáltatás - Singleton, mert a DocumentAnalysisClient újrafelhasználható ===
var ocrEndpoint = builder.Configuration["AzureDocumentIntelligence:Endpoint"] ?? "";
var ocrApiKey = builder.Configuration["AzureDocumentIntelligence:ApiKey"] ?? "";

if (!string.IsNullOrEmpty(ocrEndpoint) && !string.IsNullOrEmpty(ocrApiKey)
    && ocrApiKey != "SecretApiKeyStoredLocally")
{
    builder.Services.AddSingleton<IJegyzokonyvOcrService>(sp =>
        new JegyzokonyvOcrService(
            builder.Configuration,
            sp.GetRequiredService<ILogger<JegyzokonyvOcrService>>()));
}
else
{
    // Ha nincs kulcs konfigurálva, dummy service regisztrálása
    builder.Services.AddSingleton<IJegyzokonyvOcrService, DisabledOcrService>();
}