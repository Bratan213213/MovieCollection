using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MovieCollection.Models
{
    public class Movie
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(250)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? PosterUrl { get; set; }

        // Унікальний токен від TMDB для запобігання дублікатам
        public string? TmdbId { get; set; }

        [MaxLength(50)]
        public string Genre { get; set; } = "Фільм"; // Фільм, Серіал, Аніме

        public int? ReleaseYear { get; set; }

        public double Rating { get; set; } = 0.0;

        public int? Runtime { get; set; } // Тривалість фільму або однієї серії

        public int? EpisodesCount { get; set; }

        public bool IsFavorite { get; set; } = false;

        [MaxLength(100)]
        public string WatchStatus { get; set; } = "Переглянуто"; // Переглянуто, Дивлюсь, В планах

    }
}