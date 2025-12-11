using LocationTracker.Models;
using Microsoft.Maui.Graphics;

namespace LocationTracker.Utilities
{
    public class HeatMapGenerator
    {
        public static Color GetColorFromIntensity(double intensity)
        {
            // Intensity from 0 to 1
            intensity = Math.Max(0, Math.Min(1, intensity));

            if (intensity < 0.25)
            {
                // Blue to Cyan
                double ratio = intensity / 0.25;
                return Color.FromRgb(0, 0.5 + ratio * 0.5, 1);
            }
            else if (intensity < 0.5)
            {
                // Cyan to Green
                double ratio = (intensity - 0.25) / 0.25;
                return Color.FromRgb(0, 1, 1 - ratio);
            }
            else if (intensity < 0.75)
            {
                // Green to Yellow
                double ratio = (intensity - 0.5) / 0.25;
                return Color.FromRgb(ratio, 1, 0);
            }
            else
            {
                // Yellow to Red
                double ratio = (intensity - 0.75) / 0.25;
                return Color.FromRgb(1, 1 - ratio, 0);
            }
        }

        public static Dictionary<string, double> CalculateHeatMapIntensity(List<LocationData> locations, int gridSize = 20)
        {
            var heatMap = new Dictionary<string, double>();

            if (locations.Count == 0)
                return heatMap;

            // Find bounds
            var minLat = locations.Min(l => l.Latitude);
            var maxLat = locations.Max(l => l.Latitude);
            var minLng = locations.Min(l => l.Longitude);
            var maxLng = locations.Max(l => l.Longitude);

            var latRange = maxLat - minLat;
            var lngRange = maxLng - minLng;

            // Create grid and count locations in each cell
            var grid = new Dictionary<string, int>();

            foreach (var location in locations)
            {
                var gridLat = (int)((location.Latitude - minLat) / latRange * gridSize);
                var gridLng = (int)((location.Longitude - minLng) / lngRange * gridSize);
                var key = $"{gridLat},{gridLng}";

                if (!grid.ContainsKey(key))
                    grid[key] = 0;
                grid[key]++;
            }

            // Normalize to 0-1 range
            var maxCount = grid.Values.Max();

            foreach (var kvp in grid)
            {
                heatMap[kvp.Key] = (double)kvp.Value / maxCount;
            }

            return heatMap;
        }

        public static List<(double Latitude, double Longitude, double Intensity)> GetHeatMapDataPoints(
            List<LocationData> locations, double radiusInMeters = 100)
        {
            var dataPoints = new List<(double, double, double)>();

            if (locations.Count == 0)
                return dataPoints;

            // Grid-based clustering
            var gridSize = 50; // meters
            var clustered = new Dictionary<string, List<LocationData>>();

            foreach (var location in locations)
            {
                var gridLat = (int)(location.Latitude * 111000 / gridSize);
                var gridLng = (int)(location.Longitude * 111000 / gridSize);
                var key = $"{gridLat},{gridLng}";

                if (!clustered.ContainsKey(key))
                    clustered[key] = new List<LocationData>();
                clustered[key].Add(location);
            }

            // Calculate centroid and intensity for each cluster
            var maxCount = clustered.Values.Max(c => c.Count);

            foreach (var cluster in clustered.Values)
            {
                var avgLat = cluster.Average(l => l.Latitude);
                var avgLng = cluster.Average(l => l.Longitude);
                var intensity = (double)cluster.Count / maxCount;

                dataPoints.Add((avgLat, avgLng, intensity));
            }

            return dataPoints;
        }
    }
}
