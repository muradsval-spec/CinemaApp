using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL;

public class InMemoryTicketRepository : ITicketRepository
{
    private static readonly List<Ticket> _tickets = new()
    {
        new Ticket
        {
            Id = 1,
            SessionId = 2,
            Row = 1,
            Seat = 3,
            CustomerName = "Əli Məmmədov",
            Price = 9.00m,
            SoldAt = DateTime.Now.AddHours(-3)
        },
        new Ticket
        {
            Id = 2,
            SessionId = 2,
            Row = 1,
            Seat = 4,
            CustomerName = "Leyla Həsənova",
            Price = 9.00m,
            SoldAt = DateTime.Now.AddHours(-3)
        },
        new Ticket
        {
            Id = 3,
            SessionId = 3,
            Row = 2,
            Seat = 5,
            CustomerName = "Murad Əliyev",
            Price = 10.00m,
            SoldAt = DateTime.Now.AddHours(-4)
        }
    };

    public List<Ticket> GetAll() => _tickets.ToList();

    public List<Ticket> GetBySessionId(int sessionId) =>
        _tickets.Where(t => t.SessionId == sessionId).ToList();

    public Ticket? GetById(int id) =>
        _tickets.FirstOrDefault(t => t.Id == id);

    public void Add(Ticket ticket)
    {
        ticket.Id = _tickets.Count == 0 ? 1 : _tickets.Max(t => t.Id) + 1;
        _tickets.Add(ticket);
    }

    public void Delete(int id)
    {
        var existing = _tickets.FirstOrDefault(t => t.Id == id);
        if (existing is not null)
        {
            _tickets.Remove(existing);
        }
    }
}