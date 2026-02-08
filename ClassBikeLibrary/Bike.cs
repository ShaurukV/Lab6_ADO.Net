using System;
namespace ClassBikeLibrary
{
    public enum BikeType
    {
        Mountain,
        City,
        Road,
        Hybrid,
        Electric,
        BMX
    }

    public class Bike
    {
        public string ID { get; set; }
        public string Name { get; set; }
        public string SerialNumber { get; set; }
        public BikeType BikeType { get; set; }

        public Bike() { }

        public static Bike Create(string id, string name, string serialNumber, BikeType bikeType)
        {
            return new Bike
            {
                ID = id,
                Name = name,
                SerialNumber = serialNumber,
                BikeType = bikeType
            };
        }

        public string PrintObject()
        {
            return $"Bike: {Name}, Serial: {SerialNumber}, Type: {BikeType}, ID: {ID}";
        }

        public string Ride(int distance)
        {
            return $"Bike {Name} rode {distance} km";
        }

        public void ChangeSerialNumber(string newSerial)
        {
            SerialNumber = newSerial;
        }
    }
}