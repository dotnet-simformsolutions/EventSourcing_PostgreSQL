namespace EventSourcingApiDemo.Models
{
    public record OpenAccountRequest(string OwnerName, decimal InitialBalance);
}
