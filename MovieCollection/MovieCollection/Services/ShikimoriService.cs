using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MovieCollection.Models;

namespace MovieCollection.Services
{
    public class ShikimoriService
    {
        private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://shikimori.one/api";

        public ShikimoriService(HttpClient httpClient)
        {
            _httpClient = httpClient;
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "MovieCollectionApp/1.0");
        }

        public async Task<List<Movie>> SearchAsync(string title)
        {
            var animeList = new List<Movie>();
            string url = $"{BaseUrl}/animes?search={Uri.EscapeDataString(title)}&limit=20";

            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return animeList;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);

                if (doc.RootElement.ValueKind != JsonValueKind.Array) return animeList;

                foreach (var item in doc.RootElement.EnumerateArray())
                {
                    string animeTitle = item.TryGetProperty("name", out var eng) ? eng.GetString() ?? "" : "";

                    if (string.IsNullOrEmpty(animeTitle))
                    {
                        animeTitle = item.TryGetProperty("russian", out var ru) ? ru.GetString() ?? "Untitled" : "Untitled";
                    }

                    string airedOn = item.TryGetProperty("aired_on", out var a) ? a.GetString() ?? "" : "";
                    int year = 0;
                    if (!string.IsNullOrEmpty(airedOn) && airedOn.Length >= 4)
                    {
                        int.TryParse(airedOn.Substring(0, 4), out year);
                    }

                    string fullPosterUrl = "";
                    if (item.TryGetProperty("image", out var imgElement))
                    {
                        string originalUrl = imgElement.TryGetProperty("original", out var orig) ? orig.GetString() ?? "" : "";
                        if (!string.IsNullOrEmpty(originalUrl))
                        {
                            fullPosterUrl = originalUrl.StartsWith("http") ? originalUrl : $"https://shikimori.one{originalUrl}";
                        }
                    }

                    string scoreString = item.TryGetProperty("score", out var s) ? s.GetString() ?? "0.0" : "0.0";
                    double.TryParse(scoreString.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double rating);

                    int rawId = item.TryGetProperty("id", out var idElem) ? idElem.GetInt32() : 0;

                    int episodesCount = item.TryGetProperty("episodes", out var ep) ? ep.GetInt32() : 0;
                    if (episodesCount == 0)
                    {
                        episodesCount = item.TryGetProperty("episodes_aired", out var epAired) ? epAired.GetInt32() : 0;
                    }

                    animeList.Add(new Movie
                    {
                        Id = rawId,               
                        TmdbId = rawId.ToString(),
                        Title = animeTitle,
                        ReleaseYear = year > 0 ? year : null,
                        PosterUrl = fullPosterUrl,
                        Rating = rating,
                        Genre = "Аніме",
                        EpisodesCount = episodesCount > 0 ? episodesCount : 1,
                        Description = "Опис буде завантажено при додаванні."
                    });
                }
            }
            catch (Exception)
            {
                // Заглушка безпеки
            }

            return animeList;
        }

        public async Task<Movie?> GetDetailsAsync(int animeId)
        {
            string url = $"{BaseUrl}/animes/{animeId}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode) return null;

                string jsonString = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonString);
                var root = doc.RootElement;

                string title = root.TryGetProperty("name", out var eng) ? eng.GetString() ?? "" : "";
                if (string.IsNullOrEmpty(title))
                {
                    title = root.TryGetProperty("russian", out var ru) ? ru.GetString() ?? "Untitled" : "Untitled";
                }

                string description = root.TryGetProperty("description", out var desc) ? desc.GetString() ?? "" : "";

                if (!string.IsNullOrEmpty(description))
                {
                    description = CleanShikimoriDescription(description);

                    string translated = await TranslateTextAsync(description, "en");

                    if (!string.IsNullOrWhiteSpace(translated) && translated != description)
                    {
                        description = translated;
                    }
                    else
                    {
                        string englishBackup = await GetEnglishDescriptionFromMALAsync(title);
                        if (!string.IsNullOrEmpty(englishBackup))
                        {
                            description = englishBackup;
                        }
                        else
                        {
                            description = "No English description found for this anime.";
                        }
                    }
                }
                else
                {
                    // Якщо на Шикіморі взагалі порожньо, стукаємо до бази MAL
                    description = await GetEnglishDescriptionFromMALAsync(title) ?? "No description available.";
                }

                string fullPosterUrl = "";
                if (root.TryGetProperty("image", out var imgElement))
                {
                    string originalUrl = imgElement.TryGetProperty("original", out var orig) ? orig.GetString() ?? "" : "";
                    if (!string.IsNullOrEmpty(originalUrl))
                    {
                        fullPosterUrl = originalUrl.StartsWith("http") ? originalUrl : $"https://shikimori.one{originalUrl}";
                    }
                }

                string scoreString = root.TryGetProperty("score", out var s) ? s.GetString() ?? "0.0" : "0.0";
                double.TryParse(scoreString.Replace(',', '.'), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out double rating);

                string airedOn = root.TryGetProperty("aired_on", out var a) ? a.GetString() ?? "" : "";
                int year = 0;
                if (!string.IsNullOrEmpty(airedOn) && airedOn.Length >= 4)
                {
                    int.TryParse(airedOn.Substring(0, 4), out year);
                }

                int? episodesCount = root.TryGetProperty("episodes", out var ep) ? ep.GetInt32() : null;
                int? runtime = root.TryGetProperty("duration", out var dur) ? dur.GetInt32() : null;

                return new Movie
                {
                    Title = title,
                    Description = description,
                    PosterUrl = fullPosterUrl,
                    Genre = "Аніме",
                    ReleaseYear = year > 0 ? year : null,
                    Rating = rating,
                    EpisodesCount = episodesCount > 0 ? episodesCount : 1,
                    Runtime = runtime > 0 ? runtime : 24,
                    WatchStatus = "В планах",
                    IsFavorite = false,
                    TmdbId = animeId.ToString()
                };
            }
            catch (Exception)
            {
                return null;
            }
        }

        private async Task<string?> GetEnglishDescriptionFromMALAsync(string animeTitle)
        {
            try
            {
                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("User-Agent", "MovieCollectionApp/1.0");

                string malSearchUrl = $"https://api.jikan.moe/v4/anime?q={Uri.EscapeDataString(animeTitle)}&limit=1";
                var malResponse = await client.GetAsync(malSearchUrl);

                if (!malResponse.IsSuccessStatusCode) return null;

                string malJson = await malResponse.Content.ReadAsStringAsync();
                using var malDoc = JsonDocument.Parse(malJson);

                if (malDoc.RootElement.TryGetProperty("data", out var dataArr) && dataArr.ValueKind == JsonValueKind.Array && dataArr.GetArrayLength() > 0)
                {
                    var firstAnime = dataArr[0];
                    if (firstAnime.TryGetProperty("synopsis", out var synElem) && !string.IsNullOrEmpty(synElem.GetString()))
                    {
                        string synopsis = synElem.GetString()!;
                        return synopsis.Replace("[Written by MAL Rewrite]", "").Trim();
                    }
                }
            }
            catch
            {
                // Якщо і MAL недоступний, повернемо null
            }
            return null;
        }

        private string CleanShikimoriDescription(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";

            string result = Regex.Replace(input, @"\[(character|anime|manga|person|comment|topic|club|collection|user)(=[^\]]*)?\]", "");
            result = Regex.Replace(result, @"\[/(character|anime|manga|person|comment|topic|club|collection|user)\]", "");
            result = Regex.Replace(result, @"\[/?(b|i|u|s|url|span|center|quote|code)(=[^\]]*)?\]", "");
            result = Regex.Replace(result, @"\n+", "\n").Trim();

            return result;
        }

        private async Task<string> TranslateTextAsync(string text, string targetLanguage)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";

            string textToTranslate = text.Length > 450 ? text.Substring(0, 450) + "..." : text;
            string url = $"https://api.mymemory.translated.net/get?q={Uri.EscapeDataString(textToTranslate)}&langpair=autodetect|{targetLanguage}";

            try
            {
                using var client = new HttpClient();
                var response = await client.GetAsync(url);
                if (!response.IsSuccessStatusCode) return text;

                string jsonResponse = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(jsonResponse);

                if (doc.RootElement.TryGetProperty("responseData", out var resData) &&
                    resData.TryGetProperty("translatedText", out var transText))
                {
                    return transText.GetString() ?? text;
                }
            }
            catch (Exception)
            {
                // Ігнорування помилок 
            }

            return text;
        }
    }
}