using HealthHarmony.Addresses.Interfaces;
using HealthHarmony.Models.Addresses;
using HealthHarmony.Models.Addresses.Entities;

namespace HealthHarmony.Addresses.Services
{
    /// <summary>
    /// Offline replacement for the Geoapify geocoder, used when no Geoapify key is configured.
    /// Always returns fixed coordinates (Warsaw city centre).
    /// </summary>
    public class StubAddressesService : IAddressesService
    {
        public Task<Coordinates> GetLatAndLong(Address address)
        {
            return Task.FromResult(new Coordinates { Latitude = 52.2297, Longitude = 21.0122 });
        }
    }
}
