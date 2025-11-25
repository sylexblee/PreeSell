using System.Globalization;
using System.Runtime;
using System.Security.Claims;
using Application.Web.Authentication;
using Application.Web.Modules;
using Application.Web.Modules.Daemons;
using Application.Web.Secrets;
using BytexDigital.Blazor.Components.CookieConsent;
using DbAccess.Classifieds.Context;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Quartz;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var dbConfig = builder.Configuration.GetSection("DB")
                      .Get<DbConfig>();
var authConfig = builder.Configuration.GetSection("OpenIDConnectSettings")
                        .Get<AuthConfig>();
var cdnConfig = builder.Configuration.GetSection("CDN")
                       .Get<CdnConfig>();
var googleAdSenseConfig = builder.Configuration.GetSection("GoogleAdSense")
                                 .Get<GoogleAdSenseConfig>();

ArgumentNullException.ThrowIfNull(
    dbConfig,
    "Cannot parse Database Configuration, make sure all environment variables are set correctly;");
ArgumentNullException.ThrowIfNull(
    authConfig,
    "Cannot parse Authentication Configuration, make sure all environment variables are set correctly;");
ArgumentNullException.ThrowIfNull(
    cdnConfig,
    "Cannot parse CDN Configuration, make sure all environment variables are set correctly;");
ArgumentNullException.ThrowIfNull(
    googleAdSenseConfig,
    "Cannot parse Google AdSense Configuration, make sure all environment variables are set correctly;");

if (dbConfig is null || authConfig is null || cdnConfig is null)
{
    throw new ApplicationException("Config must be present");
}

const string msOidcScheme = "MicrosoftOidc";

builder.Services.AddScoped<UserProfileService>();
builder.Services
       .AddScoped<AuthenticationStateProvider, UserAuthenticationProvider>();

builder.Services.AddAuthentication(options =>
                                   {
                                       options.DefaultScheme
                                           = CookieAuthenticationDefaults
                                              .AuthenticationScheme;
                                       options.DefaultChallengeScheme
                                           = msOidcScheme;
                                   })
       .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme)
       .AddOpenIdConnect(
            msOidcScheme,
            options =>
            {
                options.Authority = authConfig.Authority;
                options.ClientId = authConfig.ClientId;
                options.ClientSecret = authConfig.ClientSecret;

                options.SignInScheme = CookieAuthenticationDefaults
                   .AuthenticationScheme;
                options.ResponseType = OpenIdConnectResponseType.Code;

                options.SaveTokens = true;
                options.GetClaimsFromUserInfoEndpoint = true;

                options.Scope.Add(OpenIdConnectScope.OpenIdProfile);


                options.MapInboundClaims = false;
                options.TokenValidationParameters.NameClaimType
                    = JwtRegisteredClaimNames.Name;
                options.TokenValidationParameters.RoleClaimType = "role";

                options.RequireHttpsMetadata = false;
                options.Events = new OpenIdConnectEvents
                                 {
                                     OnTokenValidated = async context =>
                                     {
                                         var claimsIdentity = context
                                            .Principal.Identity;
                                         var userProfileService
                                             = context.HttpContext
                                                .RequestServices
                                                .GetRequiredService<
                                                     UserProfileService>();
                                         await userProfileService
                                            .SyncUserProfile(
                                                 claimsIdentity as
                                                     ClaimsIdentity);
                                     }
                                 };
            });

builder.Services.AddAuthorization(options =>
                                  {
                                      options.AddPolicy(
                                          "AdminOnly",
                                          policy => policy.RequireClaim(
                                              "admin",
                                              "true"));
                                  });
builder.Services.AddCascadingAuthenticationState();

// Add services to the container.
builder.Services.AddRazorComponents()
       .AddInteractiveServerComponents();

builder.Services.AddDbContextFactory<ClassifiedsContext>(opt => opt.UseNpgsql(
    dbConfig.BuildConnectionString()));

builder.Services.AddSingleton<CdnConfig>(options => cdnConfig with { });

builder.Services.AddSingleton<GoogleAdSenseConfig>(options
                                                       => new
                                                           GoogleAdSenseConfig(
                                                               googleAdSenseConfig
                                                                  .AdClient,
                                                               googleAdSenseConfig
                                                                  .AdSlot));

builder.Services.AddAntDesign();

builder.Services.AddCookieConsent(options =>
                                  {
                                      options.Revision = 1;
                                      options.PolicyUrl = "/legal/privacy";

                                      options.UseDefaultConsentPrompt(prompt =>
                                      {
                                          prompt.Position
                                              = ConsentModalPosition
                                                 .BottomCenter;
                                          prompt.Layout
                                              = ConsentModalLayout
                                                 .Cloud;
                                          prompt
                                                 .SecondaryActionOpensSettings
                                              = false;
                                          prompt
                                                 .AcceptAllButtonDisplaysFirst
                                              = false;


                                          // Set this property to overwrite the default setting.
                                          //prompt.Theme = ThemeOptions.Light;
                                      });


                                      options.SettingsTitleText
                                          = new Dictionary<string, string>()
                                            {
                                                ["de"]
                                                    = "Datenschutzeinstellungen"
                                            };


                                      options.SettingsDescriptionText
                                          = new Dictionary<string, string>()
                                            {
                                                ["de"]
                                                    = "Wir verwenden Cookies und andere Technologien auf unserer Website. Einige von ihnen sind essenziell, während andere uns helfen, diese Website und Ihre Erfahrung zu verbessern. Personenbezogene Daten können verarbeitet werden (z. B. IP-Adressen), z. B. für personalisierte Anzeigen und Inhalte oder Anzeigen- und Inhaltsmessung. Weitere Informationen über die Verwendung Ihrer Daten finden Sie in unserer Datenschutzerklärung. Hier finden Sie eine Übersicht über alle verwendeten Cookies. Sie können Ihre Einwilligung zu ganzen Kategorien geben oder sich weitere Informationen anzeigen lassen und so nur bestimmte Cookies auswählen."
                                            };
                                      options.ShowPolicyText
                                          = new Dictionary<string, string>
                                            {
                                                ["de"]
                                                    = "Datenschutzerklärung anzeigen"
                                            };


                                      options.Categories.Add(
                                          new CookieCategory()
                                          {
                                              TitleText
                                                  = new Dictionary<string,
                                                        string>
                                                    {
                                                        ["de"]
                                                            = "Externe Medien"
                                                    },
                                              DescriptionText =
                                              {
                                                  ["de"]
                                                      = "Inhalte von Videoplattformen und Social-Media-Plattformen werden standardmäßig blockiert. Wenn Cookies von externen Medien akzeptiert werden, bedarf der Zugriff auf diese Inhalte keiner manuellen Einwilligung mehr"
                                              },
                                              Identifier = "external-media",

                                              Services =
                                              {
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "facebook",
                                                      PolicyUrl
                                                          = "https://www.facebook.com/privacy/explanation",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "Facebook"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          },
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "google-maps",
                                                      PolicyUrl
                                                          = "https://policies.google.com/privacy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "Google Maps"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "instagram",
                                                      PolicyUrl
                                                          = "https://www.instagram.com/legal/privacy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "Instagram"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "openstreetmap",
                                                      PolicyUrl
                                                          = "https://wiki.osmfoundation.org/wiki/Privacy_Policy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "OpenStreetMap"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "x",
                                                      PolicyUrl
                                                          = "https://x.com/privacy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "X"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "vimeo",
                                                      PolicyUrl
                                                          = "https://vimeo.com/privacy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "Vimeo"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  },
                                                  new
                                                  CookieCategoryService()
                                                  {
                                                      Identifier
                                                          = "Youtube",
                                                      PolicyUrl
                                                          = "https://policies.google.com/privacy",
                                                      TitleText =
                                                      {
                                                          ["de"]
                                                              = "Youtube"
                                                      },
                                                      ShowPolicyText
                                                          =
                                                          {
                                                              ["de"]
                                                                  = "Datenschutzerklärung"
                                                          }
                                                  }
                                              }
                                          });

                                      options.ConsentTitleText["de"]
                                          = "Datenschutzeinstellungen";
                                      options.ConsentNecessaryOnlyText["de"]
                                          = "Nur essenzielle Cookies akzeptieren";
                                      options.ConsentDescriptionText["de"]
                                          = "Wir verwenden Cookies und andere Technologien auf unserer Website. Einige von ihnen sind essenziell, während andere uns helfen, diese Website und Ihre Erfahrung zu verbessern. Personenbezogene Daten können verarbeitet werden (z. B. IP-Adressen), z. B. für personalisierte Anzeigen und Inhalte oder Anzeigen- und Inhaltsmessung. Weitere Informationen über die Verwendung Ihrer Daten finden Sie in unserer Datenschutzerklärung. Sie können Ihre Auswahl jederzeit unter Einstellungen widerrufen oder anpassen.";
                                      options
                                         .SettingsContinueWithSelectedPreferencesText
                                              ["de"] = "Speichern";
                                  });

builder.Services.AddQuartz();

builder.Services.AddQuartzHostedService(options =>
                                        {
                                            options.WaitForJobsToComplete
                                                = true;
                                        });

var app = builder.Build();

CultureInfo.CurrentCulture = new CultureInfo("de-DE", false);
app.UseRequestLocalization("de-DE");

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.MapGet(
    "users/me",
    (ClaimsPrincipal claimsPrincipal) =>
    {
        return claimsPrincipal.Claims.ToDictionary(c => c.Type, c => c.Value);
    });


app.UseAuthentication();
app.UseAuthorization();

app.MapRazorComponents<App>()
   .AddInteractiveServerRenderMode();

app.MapStaticAssets();
app.UseAntiforgery();

app.MapGroup("/authentication")
   .MapLoginAndLogout();

await ExpiredClassifiedsDaemon.AddJob(
    app.Services.GetRequiredService<ISchedulerFactory>());

await app.RunAsync();