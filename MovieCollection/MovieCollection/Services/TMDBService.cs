using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MovieCollection.Models;

namespace MovieCollection.Services
{
    public class TMDBService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private const string BaseUrl = "https://api.themoviedb.org/3";

        public TMDBService(HttpClient httpClient, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _apiKey = configuration["TMDB:ApiKey"] ?? "YOUR_DEFAULT_API_KEY";
        }

        public async Task<List<Movie>> SearchAsync(string title, string category)
        {
            var movies = new List<Movie>();
            string endpoint = category == "movie" ? "movie" : "tv";
            string url = $"{BaseUrl}/search/{endpoint}?api_key={_apiKey}&query={Uri.EscapeDataString(title)}&language=uk-UA";

            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"[TMDB ERROR] Статус: {response.StatusCode}");
                    return movies;
                }

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);

                if (!doc.RootElement.TryGetProperty("results", out var resultsElement) || resultsElement.ValueKind != JsonValueKind.Array)
                {
                    return movies;
                }

                foreach (var item in resultsElement.EnumerateArray())
                {
                    string movieTitle = "";
                    if (item.TryGetProperty("title", out var tElem)) movieTitle = tElem.GetString() ?? "";
                    if (string.IsNullOrEmpty(movieTitle) && item.TryGetProperty("name", out var nElem)) movieTitle = nElem.GetString() ?? "";

                    if (string.IsNullOrEmpty(movieTitle)) continue;

                    string releaseDate = "";
                    if (item.TryGetProperty("release_date", out var rdElem)) releaseDate = rdElem.GetString() ?? "";
                    if (string.IsNullOrEmpty(releaseDate) && item.TryGetProperty("first_air_date", out var fadElem)) releaseDate = fadElem.GetString() ?? "";

                    int year = 0;
                    if (!string.IsNullOrEmpty(releaseDate) && releaseDate.Length >= 4)
                    {
                        int.TryParse(releaseDate.Substring(0, 4), out year);
                    }

                    string posterPath = "";
                    if (item.TryGetProperty("poster_path", out var pElem) && pElem.ValueKind == JsonValueKind.String)
                    {
                        posterPath = pElem.GetString() ?? "";
                    }

                    string fullPosterUrl = !string.IsNullOrEmpty(posterPath)
                        ? $"https://image.tmdb.org/t/p/w500{posterPath}"
                        : "";

                    double rating = 0.0;
                    if (item.TryGetProperty("vote_average", out var vElem))
                    {
                        rating = vElem.ValueKind == JsonValueKind.Number ? vElem.GetDouble() : 0.0;
                    }

                    int rawId = 0;
                    if (item.TryGetProperty("id", out var idElem) && idElem.ValueKind == JsonValueKind.Number)
                    {
                        rawId = idElem.GetInt32();
                    }

                    int? episodes = null;
                    if (item.TryGetProperty("number_of_episodes", out var epElem) && epElem.ValueKind == JsonValueKind.Number)
                    {
                        episodes = epElem.GetInt32();
                    }

                    movies.Add(new Movie
                    {
                        Id = rawId,
                        TmdbId = rawId.ToString(),
                        Title = movieTitle,
                        ReleaseYear = year > 0 ? year : null,
                        PosterUrl = fullPosterUrl,
                        Rating = rating,
                        EpisodesCount = episodes,
                        Genre = category == "movie" ? "Фільм" : (category == "anime" ? "Аніме" : "Серіал"),
                        Description = "Опис завантажиться автоматично при додаванні."
                    });
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TMDB SEARCH EXCEPTION] {ex.Message}");
            }

            return movies;
        }

        public async Task<Movie?> GetDetailsAsync(int id, string type)
        {
            string endpoint = type == "movie" ? "movie" : "tv";
            string url = $"{BaseUrl}/{endpoint}/{id}?api_key={_apiKey}&language=uk-UA";

            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var root = doc.RootElement;

                string movieTitle = "";
                if (root.TryGetProperty("title", out var tElem)) movieTitle = tElem.GetString() ?? "";
                if (string.IsNullOrEmpty(movieTitle) && root.TryGetProperty("name", out var nElem)) movieTitle = nElem.GetString() ?? "";

                string releaseDate = "";
                if (root.TryGetProperty("release_date", out var rdElem)) releaseDate = rdElem.GetString() ?? "";
                if (string.IsNullOrEmpty(releaseDate) && root.TryGetProperty("first_air_date", out var fadElem)) releaseDate = fadElem.GetString() ?? "";

                int year = 0;
                if (!string.IsNullOrEmpty(releaseDate) && releaseDate.Length >= 4)
                {
                    int.TryParse(releaseDate.Substring(0, 4), out year);
                }

                int runtime = 0;
                if (root.TryGetProperty("runtime", out var rtElem) && rtElem.ValueKind == JsonValueKind.Number)
                {
                    runtime = rtElem.GetInt32();
                }
                else if (root.TryGetProperty("episode_run_time", out var ertElem) && ertElem.ValueKind == JsonValueKind.Array && ertElem.GetArrayLength() > 0)
                {
                    runtime = ertElem[0].GetInt32();
                }

                string posterPath = "";
                if (root.TryGetProperty("poster_path", out var pElem) && pElem.ValueKind == JsonValueKind.String)
                {
                    posterPath = pElem.GetString() ?? "";
                }

                string fullPosterUrl = !string.IsNullOrEmpty(posterPath)
                    ? $"https://image.tmdb.org/t/p/w500{posterPath}"
                    : "";

                double rating = 0.0;
                if (root.TryGetProperty("vote_average", out var vElem) && vElem.ValueKind == JsonValueKind.Number)
                {
                    rating = vElem.GetDouble();
                }

                int episodesCount = 0;
                if (root.TryGetProperty("number_of_episodes", out var epElem) && epElem.ValueKind == JsonValueKind.Number)
                {
                    episodesCount = epElem.GetInt32();
                }

                string overviewText = "";
                if (root.TryGetProperty("overview", out var ovElem) && ovElem.ValueKind == JsonValueKind.String)
                {
                    overviewText = ovElem.GetString() ?? "";
                }

                if (string.IsNullOrEmpty(overviewText))
                {
                    overviewText = "Опис відсутній.";
                }

                return new Movie
                {
                    Title = movieTitle,
                    ReleaseYear = year > 0 ? year : null,
                    PosterUrl = fullPosterUrl,
                    Rating = rating,
                    Runtime = runtime,
                    EpisodesCount = episodesCount,
                    Genre = type == "movie" ? "Фільм" : "Серіал",
                    WatchStatus = "В планах",
                    IsFavorite = false,
                    Description = overviewText,
                    TmdbId = id.ToString()
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TMDB DETAILS EXCEPTION] {ex.Message}");
                return null;
            }
        }
    }
}