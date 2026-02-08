namespace ClassBikeLibrary
{
    public class Manufacturer
    {
        public bool IsAChildCompany { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }

        public Manufacturer() { }

        public static Manufacturer Create(string name, string address, bool isChildCompany)
        {
            return new Manufacturer
            {
                Name = name,
                Address = address,
                IsAChildCompany = isChildCompany
            };
        }

        public string PrintObject()
        {
            string childStatus = IsAChildCompany ? "Child Company" : "Independent";
            return $"Manufacturer: {Name}, Address: {Address}, Status: {childStatus}";
        }

        public string GetInfo()
        {
            return $"Manufacturer {Name} located at {Address}";
        }

        public void Relocate(string newAddress)
        {
            Address = newAddress;
        }
    }
}