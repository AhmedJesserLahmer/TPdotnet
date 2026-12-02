using System.ComponentModel.DataAnnotations;

namespace Cinema.Models;

public class Genre
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Le nom du genre est obligatoire")]
    [StringLength(50)]
    [Display(Name = "Nom")]
    public string Name { get; set; } = string.Empty;

    public ICollection<Movie> Movies { get; set; } = new List<Movie>();
}
