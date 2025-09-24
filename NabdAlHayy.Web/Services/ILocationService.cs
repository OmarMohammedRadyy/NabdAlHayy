namespace NabdAlHayy.Web.Services
{
    public interface ILocationService
    {
        Task<(double latitude, double longitude)?> GetLocationFromAddressAsync(string address);
        Task<string?> GetAddressFromLocationAsync(double latitude, double longitude);
        double CalculateDistance(double lat1, double lon1, double lat2, double lon2);
        Task<bool> IsLocationWithinServiceAreaAsync(double latitude, double longitude);
    }
}