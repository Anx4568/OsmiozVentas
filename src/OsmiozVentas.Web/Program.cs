using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using OsmiozVentas.Web.Api;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AuthorizePage("/Vender", Roles.Vendedor);
    options.Conventions.AuthorizePage("/Ventas/Anular", Roles.Admin);
    options.Conventions.AuthorizePage("/Eventos/Editar", Roles.Admin);
}).AddMvcOptions(options =>
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((_, _) => "Escribe un valor válido."));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/";
    options.ReturnUrlParameter = "volver";
    options.Cookie.Name = "OsmiozVentas";
    options.SlidingExpiration = false;
});
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Roles.Admin, p => p.RequireRole(Roles.Admin))
    .AddPolicy(Roles.Vendedor, p => p.RequireRole(Roles.Vendedor));

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<TokenHandler>();
builder.Services.AddHttpClient<ApiClient>((sp, http) =>
{
    http.BaseAddress = new Uri(sp.GetRequiredService<IConfiguration>()["Api:Url"]!);
    http.Timeout = TimeSpan.FromSeconds(15);
}).AddHttpMessageHandler<TokenHandler>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
    app.UseExceptionHandler("/Error");

// Formato fijo: los precios se leen igual sea cual sea el idioma del servidor o del navegador.
app.UseRequestLocalization(options =>
{
    options.SetDefaultCulture("es-PE");
    options.RequestCultureProviders.Clear();
});

app.UseStatusCodePagesWithReExecute("/Error", "?codigo={0}");

// Token caducado: cierra la sesión local y lleva al login con una explicación.
app.Use(async (contexto, siguiente) =>
{
    try
    {
        await siguiente(contexto);
    }
    catch (SesionCaducadaException)
    {
        await contexto.SignOutAsync();
        contexto.Response.Redirect("/Login?caducada=true");
    }
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

app.Run();
