using System;
using System.Collections.Generic;
using System.Text;

using System.Globalization;

namespace CinemaApp.DAL;

public class FileTicketRepository : ITicketRepository
{
    private const string FileDateFormat = "yyyy-MM-dd HH:mm";
    private readonly string _filePath;

    public FileTicketRepository(string filePath)
    {
        _filePath = filePath;
        EnsureFileExists();
    }

    public List<Ticket> GetAll()
    {
        EnsureFileExists();
        var result = new List<Ticket>();

        foreach (string line in File.ReadAllLines(_filePath))
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            string[] parts = line.Split('|');
            if (parts.Length < 7) continue;

            if (int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int sessionId) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int row) &&
                int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int seat) &&
                decimal.TryParse(parts[5], NumberStyles.Number, CultureInfo.InvariantCulture, out decimal price) &&
                DateTime.TryParseExact(parts[6], FileDateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime soldAt))
            {
                result.Add(new Ticket
                {
                    Id = id,
                    SessionId = sessionId,
                    Row = row,
                    Seat = seat,
                    CustomerName = parts[4],
                    Price = price,
                    SoldAt = soldAt
                });
            }
        }

        return result;
    }

    public List<Ticket> GetBySessionId(int sessionId) =>
        GetAll().Where(t => t.SessionId == sessionId).ToList();

    public Ticket? GetById(int id) => GetAll().FirstOrDefault(t => t.Id == id);

    public void Add(Ticket ticket)
    {
        var all = GetAll();
        ticket.Id = all.Count == 0 ? 1 : all.Max(t => t.Id) + 1;
        all.Add(ticket);
        SaveAll(all);
    }

    public void Delete(int id)
    {
        var all = GetAll();
        all.RemoveAll(t => t.Id == id);
        SaveAll(all);
    }

    private void SaveAll(List<Ticket> tickets)
    {
        EnsureFileExists();
        var lines = tickets.Select(t => string.Join("|",
            t.Id.ToString(CultureInfo.InvariantCulture),
            t.SessionId.ToString(CultureInfo.InvariantCulture),
            t.Row.ToString(CultureInfo.InvariantCulture),
            t.Seat.ToString(CultureInfo.InvariantCulture),
            t.CustomerName,
            t.Price.ToString("0.00", CultureInfo.InvariantCulture),
            t.SoldAt.ToString(FileDateFormat, CultureInfo.InvariantCulture)));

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
