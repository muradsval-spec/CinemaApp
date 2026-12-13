using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CinemaApp.DAL;

public class FileMovieRepository : IMovieRepository
{
    private readonly string _filePath;

    public FileMovieRepository(string filePath)
    {
        _filePath = filePath;
        EnsureFileExists();
    }

    public List<Movie> GetAll()
    {
        EnsureFileExists();
        var result = new List<Movie>();

        foreach (string line in File.ReadAllLines(_filePath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split('|');
            if (parts.Length < 5) continue;

            if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int duration) &&
                int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ageLimit))
            {
                result.Add(new Movie
                {
                    Id = id,
                    Title = parts[1],
                    Genre = parts[2],
                    DurationMinutes = duration,
                    AgeLimit = ageLimit
                });
            }
        }

        return result;
    }

    public Movie? GetById(int id) => GetAll().FirstOrDefault(m => m.Id == id);

    public void Add(Movie movie)
    {
        var all = GetAll();
        movie.Id = all.Count == 0 ? 1 : all.Max(m => m.Id) + 1;
        all.Add(movie);
        SaveAll(all);
    }

    public void Update(Movie movie)
    {
        var all = GetAll();
        var existing = all.FirstOrDefault(m => m.Id == movie.Id);
        if (existing is null) return;

        existing.Title = movie.Title;
        existing.Genre = movie.Genre;
        existing.DurationMinutes = movie.DurationMinutes;
        existing.AgeLimit = movie.AgeLimit;
        SaveAll(all);
    }

    public void Delete(int id)
    {
        var all = GetAll();
        all.RemoveAll(m => m.Id == id);
        SaveAll(all);
    }

    private void SaveAll(List<Movie> movies)
    {
        EnsureFileExists();
        var lines = movies.Select(m => string.Join("|",
            m.Id.ToString(CultureInfo.InvariantCulture),
            m.Title,
            m.Genre,
            m.DurationMinutes.ToString(CultureInfo.InvariantCulture),
            m.AgeLimit.ToString(CultureInfo.InvariantCulture)));

        File.WriteAllLines(_filePath, lines);
    }

    private void EnsureFileExists()
    {
        string? dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        if (!File.Exists(_filePath))
            File.WriteAllText(_filePath, string.Empty);
    }
}