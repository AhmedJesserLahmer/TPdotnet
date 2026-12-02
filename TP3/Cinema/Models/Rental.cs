namespace Cinema.Models;

public class Rental
{
    public int Id { get; set; }

    // reference LOGIQUE vers Movie (autre base) : pas de navigation, pas de FK
    public int MovieId { get; set; }

    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    public DateTime RentedAt { get; set; }
}
