using Microsoft.AspNetCore.Identity;
using MovieRental.Data;
using MovieRental.Identity;
using MovieRental.Models;
using MovieRental.Repositories;

namespace MovieRental.Services;

public class CustomerService : ICustomerService
{
    private const int StandardMembership = 1;

    private readonly IGenericRepository<Customer> _customers;
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(IGenericRepository<Customer> customers, IUnitOfWork uow,
                           UserManager<ApplicationUser> users, ILogger<CustomerService> logger)
    {
        _customers = customers;
        _uow = uow;
        _users = users;
        _logger = logger;
    }

    public async Task<int?> TryCreateForUserAsync(ApplicationUser user, string? displayName)
    {
        try
        {
            var id = await CreateCustomerAsync(user, displayName);
            return id;
        }
        catch (Exception ex)
        {
            // l'utilisateur existe deja dans la base Identity : on ne bloque pas l'inscription,
            // le Customer sera cree a la premiere location (EnsureCustomerForUserAsync)
            _logger.LogWarning(ex, "Customer non créé pour {Email}, création différée", user.Email);
            _uow.DiscardPendingChanges();
            return null;
        }
    }

    public async Task<int> EnsureCustomerForUserAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId)
                   ?? throw new InvalidOperationException("Utilisateur introuvable.");

        if (user.CustomerId is int existing && await _customers.GetByIdAsync(existing) is not null)
            return existing;

        _logger.LogInformation("Création paresseuse du Customer pour {Email}", user.Email);
        return await CreateCustomerAsync(user, null);
    }

    private async Task<int> CreateCustomerAsync(ApplicationUser user, string? displayName)
    {
        // 1) base location
        var customer = new Customer
        {
            Name = string.IsNullOrWhiteSpace(displayName) ? user.Email ?? user.UserName ?? "client" : displayName.Trim(),
            Email = user.Email,
            MembershipTypeId = StandardMembership
        };
        await _customers.AddAsync(customer);
        await _uow.SaveChangesAsync();

        // 2) base identite : on memorise l'Id (pas de FK entre les deux bases)
        user.CustomerId = customer.Id;
        var res = await _users.UpdateAsync(user);
        if (!res.Succeeded)
            throw new InvalidOperationException("Liaison utilisateur/client impossible : " +
                string.Join("; ", res.Errors.Select(e => e.Description)));
        return customer.Id;
    }
}
