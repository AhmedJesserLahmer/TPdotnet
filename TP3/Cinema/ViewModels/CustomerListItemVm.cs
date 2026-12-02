namespace Cinema.ViewModels;

// projection : seulement les colonnes utiles a la liste
public class CustomerListItemVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Email { get; set; }
    public string MembershipName { get; set; } = "";
    public int DiscountPercent { get; set; }
}
