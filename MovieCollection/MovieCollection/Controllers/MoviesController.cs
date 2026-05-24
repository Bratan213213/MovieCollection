using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MovieCollection.Models;
using MovieCollection.Services;

namespace MovieCollection.Controllers
{
    public class MoviesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ShikimoriService _shikimoriService;
        private readonly TMDBService _tmdbService;

        public MoviesController(AppDbContext context, ShikimoriService shikimoriService, TMDBService tmdbService)
        {
            _context = context;
            _shikimoriService = shikimoriService;
            _tmdbService = tmdbService;
        }

        public async Task<IActionResult> Index(string genre, string status, bool? favorite)
        {
            var query = _context.Movies.AsQueryable();

            if (!string.IsNullOrEmpty(genre))
            {
                query = query.Where(m => m.Genre == genre);
                ViewData["CurrentGenre"] = genre;
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(m => m.WatchStatus == status);
                ViewData["CurrentStatus"] = status;
            }

            if (favorite.HasValue && favorite.Value)
            {
                query = query.Where(m => m.IsFavorite == true);
                ViewData["ShowFavorites"] = true;
            }

            var movies = await query.ToListAsync();
            return View(movies);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Search(string title, string category)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                TempData["ErrorMessage"] = "Будь ласка, введіть назву для пошуку.";
                return RedirectToAction(nameof(Create));
            }

            ViewBag.Category = category;

            if (category == "anime")
            {
                var results = await _shikimoriService.SearchAsync(title);
                return View("SearchResults", results);
            }
            else
            {
                var results = await _tmdbService.SearchAsync(title, category);
                return View("SearchResults", results);
            }
        }

        [HttpPost]
        public async Task<IActionResult> ConfirmAdd(int tmdbId, string type, string category, string? animeId)
        {
            Movie movieDetails = null;
            string currentCategory = category?.ToLower()?.Trim() ?? "";
            string currentType = type?.ToLower()?.Trim() ?? "";

            try
            {
                string checkId = (currentCategory == "anime" || currentType == "anime") ? animeId : tmdbId.ToString();
                string targetGenre = (currentCategory == "anime" || currentType == "anime") ? "Аніме" :
                                     (currentType == "series" || currentType == "tv" || currentCategory == "tv" || currentCategory == "series") ? "Серіал" : "Фільм";

                if (!string.IsNullOrEmpty(checkId) && checkId != "0")
                {
                    bool isDuplicate = await _context.Movies.AnyAsync(m => m.TmdbId == checkId && m.Genre == targetGenre);
                    if (isDuplicate)
                    {
                        TempData["ErrorMessage"] = "Цей тайтл вже додано до вашої колекції!";
                        return Json(new { success = false, message = "Цей тайтл вже додано до вашої колекції!" });
                    }
                }

                if (currentCategory == "anime" || currentType == "anime")
                {
                    if (string.IsNullOrEmpty(animeId) || !int.TryParse(animeId, out int parsedAnimeId))
                    {
                        return Json(new { success = false, message = $"Помилка аніме: невірний animeId ({animeId})." });
                    }

                    movieDetails = await _shikimoriService.GetDetailsAsync(parsedAnimeId);
                }
                else
                {
                    if (tmdbId <= 0)
                    {
                        return Json(new { success = false, message = $"Помилка TMDB: tmdbId дорівнює {tmdbId} (має бути > 0)." });
                    }

                    string tmdbType = "movie";
                    if (currentType == "series" || currentType == "tv" || currentCategory == "tv" || currentCategory == "series")
                    {
                        tmdbType = "tv";
                    }

                    try
                    {
                        movieDetails = await _tmdbService.GetDetailsAsync(tmdbId, tmdbType);
                    }
                    catch (Exception tmdbEx)
                    {
                        return Json(new { success = false, message = $"Сервіс TMDB упав при запиті. Помилка: {tmdbEx.Message}" });
                    }
                }

                if (movieDetails == null)
                {
                    return Json(new { success = false, message = "API повернуло пустий об'єкт (null)." });
                }

                bool isMultiEpisode = movieDetails.Genre == "Аніме" || movieDetails.Genre == "Серіал" || currentCategory == "tv" || currentType == "tv";
                if (isMultiEpisode)
                {
                    int totalEpisodes = movieDetails.EpisodesCount ?? 1;
                    if (totalEpisodes <= 0) totalEpisodes = 1;

                    int singleEpisodeRuntime = movieDetails.Runtime ?? 0;

                    if (singleEpisodeRuntime <= 0)
                    {
                        singleEpisodeRuntime = (movieDetails.Genre == "Аніме") ? 24 : 57;
                    }

                    movieDetails.Runtime = singleEpisodeRuntime * totalEpisodes;
                }

                movieDetails.WatchStatus = "В планах";

                _context.Movies.Add(movieDetails);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = $"Тайтл \"{movieDetails.Title}\" успішно додано!";
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Критична помилка збереження: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                movie.WatchStatus = status;
                await _context.SaveChangesAsync();
                return Json(new { success = true, currentStatus = status });
            }
            return Json(new { success = false, message = "Тайтл не знайдено." });
        }

        [HttpPost]
        public async Task<IActionResult> ToggleFavorite(int id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                movie.IsFavorite = !movie.IsFavorite;
                await _context.SaveChangesAsync();
                return Json(new { success = true, isFavorite = movie.IsFavorite });
            }
            return Json(new { success = false, message = "Тайтл не знайдено." });
        }

        public async Task<IActionResult> Details(int id)
        {
            var movie = await _context.Movies.FirstOrDefaultAsync(m => m.Id == id);
            if (movie == null)
            {
                return NotFound();
            }
            return View(movie);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var movie = await _context.Movies.FindAsync(id);
            if (movie != null)
            {
                _context.Movies.Remove(movie);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Тайтл \"{movie.Title}\" успішно видалено.";
            }
            else
            {
                TempData["ErrorMessage"] = "Не вдалося знайти тайтл для видалення.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ClearAll()
        {
            var allMovies = await _context.Movies.ToListAsync();
            if (allMovies.Any())
            {
                _context.Movies.RemoveRange(allMovies);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Category(string genre, string status = "Всі")
        {
            if (string.IsNullOrEmpty(genre))
            {
                return RedirectToAction(nameof(Index));
            }

            var query = _context.Movies.Where(m => m.Genre == genre);

            if (!string.IsNullOrEmpty(status) && status != "Всі")
            {
                query = query.Where(m => m.WatchStatus == status);
            }

            var result = await query.ToListAsync();

            ViewData["CurrentGenre"] = genre;
            ViewData["CurrentStatus"] = status;

            return View(result);
        }
    }
}