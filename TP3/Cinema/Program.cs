using Cinema.Data;
using Cinema.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
{
    // messages de liaison (binding) en francais
    var m = o.ModelBindingMessageProvider;
    m.SetValueMustNotBeNullAccessor(_ => "Ce champ est obligatoire.");
    m.SetAttemptedValueIsInvalidAccessor((v, f) => $"La valeur « {v} » n'est pas valide pour {f}.");
    m.SetValueMustBeANumberAccessor(f => $"Le champ {f} doit être un nombre.");
    m.SetMissingBindRequiredValueAccessor(f => $"Le champ {f} est obligatoire.");
});

// catalogue (Movie, Genre)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"));
    // affiche le SQL envoye par EF dans la console
    if (builder.Environment.IsDevelopment())
        options.LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name }, LogLevel.Information);
});

// location (MembershipType, Customer, Rental) : autre base
builder.Services.AddDbContext<RentalDbContext>(options =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection2"));
    if (builder.Environment.IsDevelopment())
        options.LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name }, LogLevel.Information);
});

builder.Services.AddSingleton<ReviewService>();
builder.Services.AddScoped<RentalService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var catalog = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    var rental = scope.ServiceProvider.GetRequiredService<RentalDbContext>();
    catalog.Database.Migrate();
    rental.Database.Migrate();

    // HasData insere des Id explicites : on recale les sequences identity pour les prochains INSERT
    catalog.Database.ExecuteSqlRaw(
        "SELECT setval(pg_get_serial_sequence('\"Movies\"', 'Id'), GREATEST((SELECT MAX(\"Id\") FROM \"Movies\"), 1))");
    rental.Database.ExecuteSqlRaw(
        "SELECT setval(pg_get_serial_sequence('rental.\"Customers\"', 'Id'), GREATEST((SELECT MAX(\"Id\") FROM rental.\"Customers\"), 1))");
    rental.Database.ExecuteSqlRaw(
        "SELECT setval(pg_get_serial_sequence('rental.\"MembershipTypes\"', 'Id'), GREATEST((SELECT MAX(\"Id\") FROM rental.\"MembershipTypes\"), 1))");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Movie}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
