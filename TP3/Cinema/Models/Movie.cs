using System.ComponentModel.DataAnnotations;

namespace Cinema.Models;

public class Movie
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Le titre est obligatoire")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Le titre doit contenir entre 2 et 100 caractères")]
    [Display(Name = "Titre")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Choisissez un genre")]
    [Display(Name = "Genre")]
    public Guid GenreId { get; set; }
    public Genre? Genre { get; set; }

    [Display(Name = "Disponible")]
    public bool IsAvailable { get; set; } = true;
}
