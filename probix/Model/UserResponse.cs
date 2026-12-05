namespace ProBix.Model
{
    public class UserResponse
    {
        public Guid Id { get; set; }
        public string? UserName { get; set; }
        public string? UserPhone { get; set; }
        public string? BillingAddress { get; set; }
        public string? BillingPhone { get; set; }
        public string? City { get; set; }
        public string? PostalCode { get; set; }
        public string? Country { get; set; }
    }
}
