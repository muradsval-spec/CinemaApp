using CinemaApp.DAL;
using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.BLL;

public class SessionService
{
    private static readonly int[] AllowedHalls = [1, 2, 3];
    private const int CleaningMinutes = 15;

    private readonly ISessionRepository _sessionRepository;
    private readonly IMovieRepository _movieRepository;
    private readonly ITicketRepository _ticketRepository;

    public SessionService()
        : this(new InMemorySessionRepository(), new InMemoryMovieRepository(), new InMemoryTicketRepository())
    {
    }

    public SessionService(ISessionRepository sessionRepository, IMovieRepository movieRepository)
        : this(sessionRepository, movieRepository, new InMemoryTicketRepository())
    {
    }

    public SessionService(
        ISessionRepository sessionRepository,
        IMovieRepository movieRepository,
        ITicketRepository ticketRepository)
    {
        _sessionRepository = sessionRepository;
        _movieRepository = movieRepository;
        _ticketRepository = ticketRepository;
    }
    public SessionService(StorageType storageType)
        : this(
            RepositoryFactory.CreateSessionRepository(storageType),
            RepositoryFactory.CreateMovieRepository(storageType),
            RepositoryFactory.CreateTicketRepository(storageType))
    {
    }
    public List<SessionDto> GetAllOrderedByTime()
    {
        return _sessionRepository.GetAll()
            .OrderBy(s => s.StartTime)
            .Select(MapToDto)
            .ToList();
    }

    public List<SessionDto> GetTodaySessions()
    {
        DateTime today = DateTime.Today;
        return _sessionRepository.GetAll()
            .Where(s => s.StartTime.Date == today)
            .OrderBy(s => s.StartTime)
            .Select(MapToDto)
            .ToList();
    }

    public SessionDto? GetById(int id)
    {
        var session = _sessionRepository.GetById(id);
        return session is null ? null : MapToDto(session);
    }

    public SessionDto Add(int movieId, int hall, DateTime startTime, decimal price)
    {
        var movie = ValidateMovieExists(movieId);
        ValidateHall(hall);
        ValidatePrice(price);
        ValidateNotInPast(startTime);
        ValidateNoConflict(hall, startTime, movie.DurationMinutes, excludeSessionId: null);

        var session = new Session
        {
            MovieId = movieId,
            Hall = hall,
            StartTime = startTime,
            Price = price
        };

        _sessionRepository.Add(session);
        return MapToDto(session);
    }

    public void Update(int id, int movieId, int hall, DateTime startTime, decimal price)
    {
        var existing = _sessionRepository.GetById(id);
        if (existing is null)
            throw new ArgumentException($"{id} nömrəli seans tapılmadı.");

        var movie = ValidateMovieExists(movieId);
        ValidateHall(hall);
        ValidatePrice(price);
        ValidateNotInPast(startTime);

        // Q10 (bilet satılıbsa filmi və ya zalı dəyişmək olmaz) 4-cü addımda TicketRepository ilə genişlənəcək.
        if (existing.MovieId != movieId || existing.Hall != hall)
        {
            int sold = _ticketRepository.GetBySessionId(id).Count;
            if (sold > 0)
                throw new ArgumentException($"Bu seansa {sold} bilet satılıb, filmi və ya zalı dəyişmək olmaz.");
        }

        ValidateNoConflict(hall, startTime, movie.DurationMinutes, excludeSessionId: id);

        existing.MovieId = movieId;
        existing.Hall = hall;
        existing.StartTime = startTime;
        existing.Price = price;

        _sessionRepository.Update(existing);
    }

    public void Delete(int id)
    {
        int soldCount = _ticketRepository.GetBySessionId(id).Count;
        if (soldCount > 0)
        throw new ArgumentException($"Bu seansa {soldCount} bilet satılıb.");

        // Q10 (bilet satılıbsa silinməsin) 4-cü addımda TicketRepository ilə genişlənəcək.
        _sessionRepository.Delete(id);
    }

    private Movie ValidateMovieExists(int movieId)
    {
        var movie = _movieRepository.GetById(movieId);
        if (movie is null)
            throw new ArgumentException($"{movieId} nömrəli film tapılmadı.");

        return movie;
    }

    private static void ValidateHall(int hall)
    {
        if (!AllowedHalls.Contains(hall))
            throw new ArgumentException("Belə zal yoxdur. Zal 1, 2 və ya 3 olmalıdır.");
    }

    private static void ValidatePrice(decimal price)
    {
        if (price <= 0)
            throw new ArgumentException("Qiymət 0-dan böyük olmalıdır.");
    }

    private static void ValidateNotInPast(DateTime startTime)
    {
        if (startTime < DateTime.Now)
            throw new ArgumentException("Seans keçmiş vaxtda ola bilməz.");
    }

    private void ValidateNoConflict(int hall, DateTime newStart, int newDurationMinutes, int? excludeSessionId)
    {
        DateTime newOccupiedEnd = newStart.AddMinutes(newDurationMinutes + CleaningMinutes);

        var sameHallSessions = _sessionRepository.GetAll()
            .Where(s => s.Id != excludeSessionId && s.Hall == hall);

        foreach (var other in sameHallSessions)
        {
            var otherMovie = _movieRepository.GetById(other.MovieId);
            int otherDuration = otherMovie?.DurationMinutes ?? 0;
            DateTime otherOccupiedEnd = other.StartTime.AddMinutes(otherDuration + CleaningMinutes);

            bool overlaps = newStart < otherOccupiedEnd && other.StartTime < newOccupiedEnd;
            if (overlaps)
            {
                string title = otherMovie?.Title ?? "Naməlum film";
                throw new ArgumentException(
                    $"Zal {hall} bu vaxtda məşğuldur: {other.StartTime:HH:mm}–{otherOccupiedEnd:HH:mm} '{title}'");
            }
        }
    }

    private SessionDto MapToDto(Session session)
    {
        var movie = _movieRepository.GetById(session.MovieId);
        int duration = movie?.DurationMinutes ?? 0;

        return new SessionDto
        {
            Id = session.Id,
            MovieId = session.MovieId,
            MovieTitle = movie?.Title ?? "Naməlum film",
            Hall = session.Hall,
            StartTime = session.StartTime,
            EndTime = session.StartTime.AddMinutes(duration),
            Price = session.Price,
            SoldCount = _ticketRepository.GetBySessionId(session.Id).Count
        };
    }
}
