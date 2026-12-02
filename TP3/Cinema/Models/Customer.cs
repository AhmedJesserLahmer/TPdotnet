using System.ComponentModel.DataAnnotations;

namespace Cinema.Models;

public class Customer
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le nom est obligatoire")]
    [StringLength(100)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = "";

    [EmailAddress(ErrorMessage = "Adresse e-mail invalide")]
    [Display(Name = "E-mail")]
    public string? Email { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choisissez un type d'abonnement")]
    public int MembershipTypeId { get; set; }
    public MembershipType? MembershipType { get; set; }

    public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
}
