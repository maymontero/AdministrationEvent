namespace Application
{
    public class GuestResponseCompanion
    {
        public long Id { get; set; }
        public long GuestResponseId { get; set; }
        public string Name { get; set; } = "";
        public bool IsMinor { get; set; }
        public int? Age { get; set; }
        public string DietaryRestrictions { get; set; } = "";
    }
}
