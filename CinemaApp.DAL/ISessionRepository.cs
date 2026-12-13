using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL
{
    public interface ISessionRepository
    {
        List<Session> GetAll();
        Session? GetById(int id);
        void Add(Session session);
        void Update(Session session);
        void Delete(int id);
    }
}
