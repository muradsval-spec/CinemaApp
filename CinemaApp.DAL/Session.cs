using System;
using System.Collections.Generic;
using System.Text;

namespace CinemaApp.DAL
{
    public class Session
    {
        public int Id { get; set; }
        public int MovieId { get; set; }
        public int Hall { get; set; }
        public DateTime StartTime { get; set; }
        public decimal Price { get; set; }
    }
}
