using GameService.Domain.ValueObjects;
using GameService.Infrastructure.SteamApi.Models.GameSchemaResponse;
using GameService.Infrastructure.SteamApi.Models.GamesResponse;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;

namespace GameService.Infrastructure.SteamApi
{
    public class SteamApiClient : ISteamApiClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string SteamBaseUri = "https://api.steampowered.com";

        public SteamApiClient(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            // Read through IConfiguration so the key can come from user-secrets or an environment variable.
            _apiKey = configuration["STEAM_API_KEY"]
              ?? throw new InvalidOperationException("STEAM_API_KEY is not configured. Set it with dotnet user-secrets or an environment variable.");
        }
        public async Task<GameSchemaResponse?> GetAppDetails(int appId)
        {
            var response = await _httpClient.GetFromJsonAsync<GameSchemaRoot>(
                $"{SteamBaseUri}/ISteamUserStats/GetSchemaForGame/v2/?key={_apiKey}&appid={appId}");

            if (response is null || response.Game == null)
            {
                return null;
            }

            return response.Game!;
        }

        public async Task<List<Game>?> GetOwnedGames(string steamId)
        {
            try
            {
                var response = await _httpClient.GetFromJsonAsync<GamesResponseRoot>(
                $"{SteamBaseUri}/IPlayerService/GetOwnedGames/v0001/?key={_apiKey}&steamid={steamId}&format=json&include_appinfo=true&include_played_free_games=true");

                if (response is null || !response.Response.Games.Any())
                {
                    return null;
                }

                return response.Response.Games;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
