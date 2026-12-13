using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL
{
    public interface ITicketRepository
    {
        List<Ticket> GetAll();
        List<Ticket> GetBySessionId(int sessionId);
        Ticket? GetById(int id);
        void Add(Ticket ticket);
        void Delete(int id);
    }
}
