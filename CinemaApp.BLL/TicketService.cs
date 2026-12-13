using CinemaApp.DAL;
using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.BLL;

public class TicketService
{
    public const int TotalRows = 5;
    public const int TotalSeatsPerRow = 8;

    private readonly ITicketRepository _ticketRepository;
    private readonly ISessionRepository _sessionRepository;
    private readonly IMovieRepository _movieRepository;

    public TicketService()
        : this(new InMemoryTicketRepository(), new InMemorySessionRepository(), new InMemoryMovieRepository())
    {
    }

    public TicketService(
        ITicketRepository ticketRepository,
        ISessionRepository sessionRepository,
        IMovieRepository movieRepository)
    {
        _ticketRepository = ticketRepository;
        _sessionRepository = sessionRepository;
        _movieRepository = movieRepository;
    }
    public TicketService(StorageType storageType)
        : this(
            RepositoryFactory.CreateTicketRepository(storageType),
            RepositoryFactory.CreateSessionRepository(storageType),
            RepositoryFactory.CreateMovieRepository(storageType))
    {
    }
    public List<TicketDto> GetBySessionId(int sessionId)
    {
        var session = _sessionRepository.GetById(sessionId);
        if (session is null)
            throw new ArgumentException($"{sessionId} nömrəli seans tapılmadı.");

        return _ticketRepository.GetBySessionId(sessionId)
            .OrderBy(t => t.Row)
            .ThenBy(t => t.Seat)
            .Select(t => MapToDto(t, session))
            .ToList();
    }

    public List<(int Row, int Seat)> GetOccupiedSeats(int sessionId)
    {
        var session = _sessionRepository.GetById(sessionId);
        if (session is null)
            throw new ArgumentException($"{sessionId} nömrəli seans tapılmadı.");

        return _ticketRepository.GetBySessionId(sessionId)
            .Select(t => (t.Row, t.Seat))
            .ToList();
    }

    public TicketDto? GetById(int id)
    {
        var ticket = _ticketRepository.GetById(id);
        if (ticket is null) return null;

        var session = _sessionRepository.GetById(ticket.SessionId);
        if (session is null) return null;

        return MapToDto(ticket, session);
    }

    public TicketDto SellTicket(int sessionId, int row, int seat, string customerName, int customerAge)
    {
        var session = _sessionRepository.GetById(sessionId);
        if (session is null)
            throw new ArgumentException($"{sessionId} nömrəli seans tapılmadı.");

        // Q11: Bilet yalnız başlamamış seansa satılır
        if (session.StartTime <= DateTime.Now)
            throw new ArgumentException("Seans artıq başlayıb.");

        // Q12: Sıra 1–5, yer 1–8
        if (row < 1 || row > TotalRows || seat < 1 || seat > TotalSeatsPerRow)
            throw new ArgumentException("Sıra 1–5, yer 1–8 arasında olmalıdır.");

        // Q15: Müştərinin adı boş olmamalıdır
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Müştərinin adı boş ola bilməz.");

        // Q13: Satılmış yer ikinci dəfə satılmır
        bool seatTaken = _ticketRepository.GetBySessionId(sessionId)
            .Any(t => t.Row == row && t.Seat == seat);
        if (seatTaken)
            throw new ArgumentException($"Sıra {row}, yer {seat} artıq satılıb.");

        // Q14: Müştərinin yaşı filmin yaş həddindən az ola bilməz
        var movie = _movieRepository.GetById(session.MovieId);
        int ageLimit = movie?.AgeLimit ?? 0;
        if (customerAge < ageLimit)
            throw new ArgumentException($"Bu film {ageLimit}+ yaş üçündür.");

        var ticket = new Ticket
        {
            SessionId = sessionId,
            Row = row,
            Seat = seat,
            CustomerName = customerName.Trim(),
            Price = session.Price,
            SoldAt = DateTime.Now
        };

        _ticketRepository.Add(ticket);
        return MapToDto(ticket, session);
    }

    public TicketDto RefundTicket(int ticketId)
    {
        var ticket = _ticketRepository.GetById(ticketId);
        if (ticket is null)
            throw new ArgumentException($"{ticketId} nömrəli bilet tapılmadı.");

        var session = _sessionRepository.GetById(ticket.SessionId);
        if (session is null)
            throw new ArgumentException("Biletə aid seans tapılmadı.");

        // Q16: Bilet yalnız seansa ən azı 60 dəqiqə qalanda qaytarıla bilər
        TimeSpan remaining = session.StartTime - DateTime.Now;
        if (remaining.TotalMinutes < 60)
            throw new ArgumentException("Seansa 60 dəqiqədən az qalıb, bilet qaytarıla bilməz.");

        var dto = MapToDto(ticket, session);
        _ticketRepository.Delete(ticketId);
        return dto;
    }

    private TicketDto MapToDto(Ticket ticket, Session session)
    {
        var movie = _movieRepository.GetById(session.MovieId);

        return new TicketDto
        {
            Id = ticket.Id,
            SessionId = ticket.SessionId,
            MovieTitle = movie?.Title ?? "Naməlum film",
            Hall = session.Hall,
            SessionStartTime = session.StartTime,
            Row = ticket.Row,
            Seat = ticket.Seat,
            CustomerName = ticket.CustomerName,
            Price = ticket.Price,
            SoldAt = ticket.SoldAt
        };
    }
}
