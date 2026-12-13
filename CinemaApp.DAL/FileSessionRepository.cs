using System;
using System.Collections.Generic;
using System.Text;

using System.Globalization;

namespace CinemaApp.DAL;

public class FileSessionRepository : ISessionRepository
{
    private const string FileDateFormat = "yyyy-MM-dd HH:mm";
    private readonly string _filePath;

    public FileSessionRepository(string filePath)
    {
        _filePath = filePath;
        EnsureFileExists();
    }

    public List<Session> GetAll()
    {
        EnsureFileExists();
        var result = new List<Session>();

        foreach (string line in File.ReadAllLines(_filePath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split('|');
            if (parts.Length < 5) continue;

            if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int movieId) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hall) &&
                DateTime.TryParseExact(parts[3], FileDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime startTime) &&
                decimal.TryParse(parts[4], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price))
            {
                result.Add(new Session
                {
                    Id = id,
                    MovieId = movieId,
                    Hall = hall,
                    StartTime = startTime,
                    Price = price
                });
            }
        }

        return result;
    }

    public Session? GetById(int id) => GetAll().FirstOrDefault(s => s.Id == id);

    public void Add(Session session)
    {
        var all = GetAll();
        session.Id = all.Count == 0 ? 1 : all.Max(s => s.Id) + 1;
        all.Add(session);
        SaveAll(all);
    }

    public void Update(Session session)
    {
        var all = GetAll();
        var existing = all.FirstOrDefault(s => s.Id == session.Id);
        if (existing is null) return;

        existing.MovieId = session.MovieId;
        existing.Hall = session.Hall;
        existing.StartTime = session.StartTime;
        existing.Price = session.Price;
        SaveAll(all);
    }

    public void Delete(int id)
    {
        var all = GetAll();
        all.RemoveAll(s => s.Id == id);
        SaveAll(all);
    }

    private void SaveAll(List<Session> sessions)
    {
        EnsureFileExists();
        var lines = sessions.Select(s => string.Join("|",
            s.Id.ToString(CultureInfo.InvariantCulture),
            s.MovieId.ToString(CultureInfo.InvariantCulture),
            s.Hall.ToString(CultureInfo.InvariantCulture),
            s.StartTime.ToString(FileDateFormat, CultureInfo.InvariantCulture),
            s.Price.ToString("0.00", CultureInfo.InvariantCulture)));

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