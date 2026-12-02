using System.ComponentModel.DataAnnotations;

namespace MovieRental.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le titre doit contenir entre 2 et 100 caractères")]
    [Display(Name = "Titre")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Genre")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    // Q10 : jeton de concurrence. L'UPDATE devient
    // UPDATE "Movies" SET "IsAvailable" = @new WHERE "Id" = @id AND "IsAvailable" = @original
    [ConcurrencyCheck]
    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
