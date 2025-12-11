using SQLite;

namespace LocationTracker.Models
{
    [Table("Locations")]
    public class LocationData
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        public double Latitude { get; set; }

        public double Longitude { get; set; }

        public DateTime Timestamp { get; set; }

        public double Accuracy { get; set; }

        public double Altitude { get; set; }

        public double Speed { get; set; }

        public LocationData() 
        { 
            Timestamp = DateTime.UtcNow;
        }

        public LocationData(double latitude, double longitude)
        {
            Latitude = latitude;
            Longitude = longitude;
            Timestamp = DateTime.UtcNow;
        }
    }
}
