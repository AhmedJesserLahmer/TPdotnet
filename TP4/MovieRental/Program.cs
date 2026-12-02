using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using MovieRental.Data;
using MovieRental.Data.Seed;
using MovieRental.Identity;
using MovieRental.Repositories;
using MovieRental.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddControllersWithViews(o =>
{
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    m.SetAttemptedValueIsInvalidAccessor((v, f) => $"La valeur « {v} » n'est pas valide pour {f}.");
});

// ---------- Data ----------
void Sql(DbContextOptionsBuilder o, string name)
{
    o.UseNpgsql(config.GetConnectionString(name));
    if (config.GetValue<bool>("Demo:LogSql"))
        o.LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name }, LogLevel.Information);
}
builder.Services.AddDbContext<CatalogDbContext>(o => Sql(o, "Catalog"));
builder.Services.AddDbContext<RentalDbContext>(o => Sql(o, "Rental"));
builder.Services.AddDbContext<AppIdentityDbContext>(o => Sql(o, "Identity"));

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(config["MongoDb:ConnectionString"]));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(config["MongoDb:Database"]));

// ---------- Repositories ----------
builder.Services.AddScoped<IDbContextResolver, DbContextResolver>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<IReviewRepository, MongoReviewRepository>();

// ---------- Services ----------
if (config.GetValue<bool>("Demo:MovieServiceSingleton"))
    builder.Services.AddSingleton<IMovieService, MovieService>();   // Q5 : NE PAS FAIRE (captive dependency)
else
    builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IRentalService, RentalService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IReviewService, ReviewService>();

// ---------- Identity ----------
builder.Services.AddDefaultIdentity<ApplicationUser>(o => o.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppIdentityDbContext>();
builder.Services.AddRazorPages();

builder.Services.Configure<IdentityOptions>(o =>
{
    o.Password.RequiredLength = 8;
    o.Password.RequireDigit = true;
    o.Password.RequireUppercase = true;
    o.Password.RequireLowercase = true;
    o.Password.RequireNonAlphanumeric = false;
    o.User.RequireUniqueEmail = true;
});

var app = builder.Build();

// ---------- migrations + seed ----------
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var catalog = sp.GetRequiredService<CatalogDbContext>();
    var rental = sp.GetRequiredService<RentalDbContext>();
    catalog.Database.Migrate();
    rental.Database.Migrate();
    sp.GetRequiredService<AppIdentityDbContext>().Database.Migrate();

    // HasData insere des Id explicites : recale les sequences identity
    catalog.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('\"Movies\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM \"Movies\"),1))");
    rental.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('rental.\"Customers\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM rental.\"Customers\"),1))");
    rental.Database.ExecuteSqlRaw("SELECT setval(pg_get_serial_sequence('rental.\"MembershipTypes\"','Id'), GREATEST((SELECT MAX(\"Id\") FROM rental.\"MembershipTypes\"),1))");

    await IdentitySeeder.SeedAsync(sp, config, app.Logger);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();

if (config.GetValue<bool>("Demo:SwapAuthOrder"))
{
    // Q7 : ordre inverse, pour l'experience uniquement
    app.UseAuthorization();
    app.UseAuthentication();
}
else
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
