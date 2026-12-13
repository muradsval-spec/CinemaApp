using System;
using System.Collections.Generic;
using System.Text;

using System.Linq;
using CinemaApp.DAL;

namespace CinemaApp.BLL;

public class MovieRevenueDto
{
    public int MovieId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public int TicketCount { get; set; }
    public decimal TotalRevenue { get; set; }
}

public class SessionOccupancyDto
{
    public int SessionId { get; set; }
    public string MovieTitle { get; set; } = string.Empty;
    public int Hall { get; set; }
    public DateTime StartTime { get; set; }
    public int SoldCount { get; set; }
    public int Capacity { get; set; }
    public int OccupancyPercent { get; set; }
}

public class ReportService
{
    private const int HallCapacity = TicketService.TotalRows * TicketService.TotalSeatsPerRow; // 40

    private readonly IMovieRepository _movieRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly ITicketRepository _ticketRepository;

    public ReportService(StorageType storageType)
        : this(
            RepositoryFactory.CreateMovieRepository(storageType),
            RepositoryFactory.CreateSessionRepository(storageType),
            RepositoryFactory.CreateTicketRepository(storageType))
    {
    }

    public ReportService(
        IMovieRepository movieRepository,
        ISessionRepository sessionRepository,
        ITicketRepository ticketRepository)
    {
        _movieRepository = movieRepository;
        _sessionRepository = sessionRepository;
        _ticketRepository = ticketRepository;
    }

    public List<MovieRevenueDto> GetRevenueByMovie()
    {
        var movies = _movieRepository.GetAll();
        var sessions = _sessionRepository.GetAll();
        var tickets = _ticketRepository.GetAll();

        var sessionToMovie = sessions.ToDictionary(s => s.Id, s => s.MovieId);

        var statsByMovieId = tickets
            .Where(t => sessionToMovie.ContainsKey(t.SessionId))
            .GroupBy(t => sessionToMovie[t.SessionId])
            .ToDictionary(
                g => g.Key,
                g => (TicketCount: g.Count(), Revenue: g.Sum(t => t.Price)));

        return movies
            .Select(m =>
            {
                statsByMovieId.TryGetValue(m.Id, out var stat);
                return new MovieRevenueDto
                {
                    MovieId = m.Id,
                    MovieTitle = m.Title,
                    TicketCount = stat.TicketCount,
                    TotalRevenue = stat.Revenue
                };
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ThenBy(r => r.MovieId)
            .ToList();
    }

    public List<SessionOccupancyDto> GetSessionOccupancy()
    {
        var movies = _movieRepository.GetAll().ToDictionary(m => m.Id, m => m.Title);
        var sessions = _sessionRepository.GetAll().OrderBy(s => s.StartTime).ToList();
        var tickets = _ticketRepository.GetAll();

        var soldBySession = tickets
            .GroupBy(t => t.SessionId)
            .ToDictionary(g => g.Key, g => g.Count());

        return sessions
            .Select(s =>
            {
                soldBySession.TryGetValue(s.Id, out int sold);
                int percent = HallCapacity == 0 ? 0 : (int)Math.Round(sold * 100.0 / HallCapacity);
                movies.TryGetValue(s.MovieId, out string? title);

                return new SessionOccupancyDto
                {
                    SessionId = s.Id,
                    MovieTitle = title ?? "Naməlum film",
                    Hall = s.Hall,
                    StartTime = s.StartTime,
                    SoldCount = sold,
                    Capacity = HallCapacity,
                    OccupancyPercent = percent
                };
            })
            .ToList();
    }
}
