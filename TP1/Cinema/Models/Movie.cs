using System.ComponentModel.DataAnnotations;

namespace Cinema.Models;

public class Movie
{
    public int Id { get; set; }

    [Display(Name = "Titre")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Date de sortie")]
    [DataType(DataType.Date)]
    public DateTime ReleaseDate { get; set; }
}
