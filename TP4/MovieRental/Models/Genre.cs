using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Genre
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Le nom du genre est obligatoire")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Entre 2 et 50 caractères")]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
